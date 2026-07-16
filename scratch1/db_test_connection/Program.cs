using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Data Source=DESKTOP-4ASEE4U;Initial Catalog=dbtest;Integrated Security=True;TrustServerCertificate=True;";
        try
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                Console.WriteLine("Connected to Database.");

                // 1. USP_SaveInvoice
                ExecuteNonQuery(conn, @"
                    IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[USP_SaveInvoice]') AND type in (N'P', N'PC'))
                        DROP PROCEDURE [dbo].[USP_SaveInvoice];
                ");
                ExecuteNonQuery(conn, @"
                    CREATE PROCEDURE USP_SaveInvoice
                    (
                    @InvoiceNo varchar(100),
                    @InvoiceDate     datetime,
                    @CustomerId     varchar(20),
                    @TotalAmount decimal(18,2),
                    @CreatedBy varchar(20),
                    @InvoiceXML  xml
                    )
                    AS
                    begin
                    	begin try
                    		begin tran

                    			insert into tblInvoiceMst(InvoiceNo,InvoiceDate,CustomerId,TotalAmount,CreatedDate,CreatedBy,IsDeleted)
                    			VALUES (@InvoiceNo,@InvoiceDate,@CustomerId,@TotalAmount,getdate(),@CreatedBy,0)

                    			INSERT INTO tblInvoiceDet(InvoiceNo,ProductId,Qty,Price,Discount,NetAmount)
                    			SELECT @InvoiceNo,T.Item.value('(ProductId)[1]','varchar(20)'),T.Item.value('(Qty)[1]','decimal(18,2)'), 
                    			T.Item.value('(Price)[1]','DECIMAL(18,2)'),
                    			T.Item.value('(Discount)[1]','DECIMAL(18,2)'),
                    			T.Item.value('(NetAmount)[1]','DECIMAL(18,2)')
                    			from @InvoiceXML.nodes('/Items/Item') T(Item)

                    		COMMIT
                    	end try
                    	begin CATCH
                    		IF @@TRANCOUNT > 0 ROLLBACK
                    	END CATCH
                    end
                ");
                Console.WriteLine("USP_SaveInvoice recreated.");

                // 2. USP_GetInvoiceById
                ExecuteNonQuery(conn, @"
                    IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[USP_GetInvoiceById]') AND type in (N'P', N'PC'))
                        DROP PROCEDURE [dbo].[USP_GetInvoiceById];
                ");
                ExecuteNonQuery(conn, @"
                    CREATE PROCEDURE USP_GetInvoiceById
                    @ID INT
                    AS
                    BEGIN
                        SELECT ID, InvoiceNo, InvoiceDate, CustomerId, TotalAmount
                        FROM tblInvoiceMst
                        WHERE ID = @ID AND IsDeleted = 0;

                        SELECT D.ID, D.InvoiceNo, D.ProductId, P.Name AS ProductName, D.Qty, D.Price, D.Discount, D.NetAmount
                        FROM tblInvoiceDet D
                        INNER JOIN tblInvoiceMst M ON D.InvoiceNo = M.InvoiceNo
                        INNER JOIN tblProduct P ON D.ProductId = P.ID
                        WHERE M.ID = @ID;
                    END
                ");
                Console.WriteLine("USP_GetInvoiceById created.");

                // 3. USP_UpdateInvoice
                ExecuteNonQuery(conn, @"
                    IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[USP_UpdateInvoice]') AND type in (N'P', N'PC'))
                        DROP PROCEDURE [dbo].[USP_UpdateInvoice];
                ");
                ExecuteNonQuery(conn, @"
                    CREATE PROCEDURE USP_UpdateInvoice
                    (
                    @ID INT,
                    @InvoiceNo VARCHAR(100),
                    @InvoiceDate DATETIME,
                    @CustomerId VARCHAR(20),
                    @TotalAmount DECIMAL(18,2),
                    @UpdatedBy VARCHAR(20),
                    @InvoiceXML XML
                    )
                    AS
                    BEGIN
                        BEGIN TRY
                            BEGIN TRAN
                                DECLARE @OldInvoiceNo VARCHAR(100);
                                SELECT @OldInvoiceNo = InvoiceNo FROM tblInvoiceMst WHERE ID = @ID;

                                UPDATE tblInvoiceMst
                                SET InvoiceNo = @InvoiceNo,
                                    InvoiceDate = @InvoiceDate,
                                    CustomerId = @CustomerId,
                                    TotalAmount = @TotalAmount,
                                    UpdatedDate = GETDATE(),
                                    UpdatedBy = @UpdatedBy
                                WHERE ID = @ID;

                                DELETE FROM tblInvoiceDet WHERE InvoiceNo = @OldInvoiceNo;

                                INSERT INTO tblInvoiceDet(InvoiceNo, ProductId, Qty, Price, Discount, NetAmount)
                                SELECT @InvoiceNo,
                                       T.Item.value('(ProductId)[1]','varchar(20)'),
                                       T.Item.value('(Qty)[1]','decimal(18,2)'), 
                                       T.Item.value('(Price)[1]','DECIMAL(18,2)'),
                                       T.Item.value('(Discount)[1]','DECIMAL(18,2)'),
                                       T.Item.value('(NetAmount)[1]','DECIMAL(18,2)')
                                FROM @InvoiceXML.nodes('/Items/Item') T(Item);

                            COMMIT
                        END TRY
                        BEGIN CATCH
                            IF @@TRANCOUNT > 0 ROLLBACK;
                        END CATCH
                    END
                ");
                Console.WriteLine("USP_UpdateInvoice created.");

                // 4. USP_DeleteInvoice
                ExecuteNonQuery(conn, @"
                    IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[USP_DeleteInvoice]') AND type in (N'P', N'PC'))
                        DROP PROCEDURE [dbo].[USP_DeleteInvoice];
                ");
                ExecuteNonQuery(conn, @"
                    CREATE PROCEDURE USP_DeleteInvoice
                    @ID INT,
                    @DeletedBy VARCHAR(20)
                    AS
                    BEGIN
                        UPDATE tblInvoiceMst
                        SET IsDeleted = 1,
                            DeletedDate = GETDATE(),
                            DeletedBy = @DeletedBy
                        WHERE ID = @ID;
                    END
                ");
                Console.WriteLine("USP_DeleteInvoice created.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static void ExecuteNonQuery(SqlConnection conn, string query)
    {
        using (var cmd = new SqlCommand(query, conn))
        {
            cmd.ExecuteNonQuery();
        }
    }
}
