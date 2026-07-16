using DemoMVCInvoice.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Xml.Linq;

namespace DemoMVCInvoice.Services
{
    public interface IInvoiceService
    {
        Task SaveInvoice(InvoiceVM model);
        Task<List<InvoiceVM>> GetInvoiceList();
        Task<InvoiceVM?> GetInvoiceById(int id);
        Task UpdateInvoice(InvoiceVM model);
        Task DeleteInvoice(int id);
        Task<List<CustomerVM>> GetCustomers();
        Task<List<ProductVM>> GetProducts();
        Task<bool> IsInvoiceNoExists(string invoiceNo, int excludeId);
    }

    public class InvoiceService : IInvoiceService
    {
        private readonly string _connectionString = string.Empty;
        public InvoiceService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task SaveInvoice(InvoiceVM model)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("USP_SaveInvoice", con);

                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@InvoiceNo", model.InvoiceNo);
                cmd.Parameters.AddWithValue("@InvoiceDate", model.InvoiceDate);
                cmd.Parameters.AddWithValue("@CustomerId", model.CustomerId);
                cmd.Parameters.AddWithValue("@TotalAmount", model.TotalAmount);
                cmd.Parameters.AddWithValue("@CreatedBy", "Admin");
                cmd.Parameters.AddWithValue("@InvoiceXML", ConvertToXML(model.Items));

                await con.OpenAsync();

                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task<List<InvoiceVM>> GetInvoiceList()
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("USP_GetInvoiceList", con);

                cmd.CommandType = CommandType.StoredProcedure;

                await con.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    List<InvoiceVM> invoices = new List<InvoiceVM>();

                    while (await reader.ReadAsync())
                    {
                        InvoiceVM invoice = new InvoiceVM
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            InvoiceNo = reader["InvoiceNo"].ToString() ?? "",
                            InvoiceDate = Convert.ToDateTime(reader["InvoiceDate"]),
                            CustomerName = reader["CustomerName"].ToString() ?? "",
                            TotalAmount = reader["TotalAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalAmount"])
                        };

                        invoices.Add(invoice);
                    }

                    return invoices;
                }
            }
        }

        public async Task<InvoiceVM?> GetInvoiceById(int id)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("USP_GetInvoiceById", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ID", id);

                await con.OpenAsync();
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        var invoice = new InvoiceVM
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            InvoiceNo = reader["InvoiceNo"].ToString() ?? "",
                            InvoiceDate = Convert.ToDateTime(reader["InvoiceDate"]),
                            CustomerId = Convert.ToInt32(reader["CustomerId"]),
                            TotalAmount = reader["TotalAmount"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalAmount"]),
                            Items = new List<InvoiceItemVM>()
                        };

                        if (await reader.NextResultAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                invoice.Items.Add(new InvoiceItemVM
                                {
                                    ProductId = Convert.ToInt32(reader["ProductId"]),
                                    ProductName = reader["ProductName"].ToString() ?? "",
                                    Qty = Convert.ToDecimal(reader["Qty"]),
                                    Price = Convert.ToDecimal(reader["Price"]),
                                    Discount = Convert.ToDecimal(reader["Discount"]),
                                    NetAmount = Convert.ToDecimal(reader["NetAmount"])
                                });
                            }
                        }

                        return invoice;
                    }
                }
            }
            return null;
        }

        public async Task UpdateInvoice(InvoiceVM model)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("USP_UpdateInvoice", con);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@ID", model.ID);
                cmd.Parameters.AddWithValue("@InvoiceNo", model.InvoiceNo);
                cmd.Parameters.AddWithValue("@InvoiceDate", model.InvoiceDate);
                cmd.Parameters.AddWithValue("@CustomerId", model.CustomerId);
                cmd.Parameters.AddWithValue("@TotalAmount", model.TotalAmount);
                cmd.Parameters.AddWithValue("@UpdatedBy", "Admin");
                cmd.Parameters.AddWithValue("@InvoiceXML", ConvertToXML(model.Items));

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task DeleteInvoice(int id)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("USP_DeleteInvoice", con);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@ID", id);
                cmd.Parameters.AddWithValue("@DeletedBy", "Admin");

                await con.OpenAsync();
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task<List<CustomerVM>> GetCustomers()
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("SELECT ID, Name FROM tblCustomer WHERE IsDeleted = 0 OR IsDeleted IS NULL", con);
                await con.OpenAsync();
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    var list = new List<CustomerVM>();
                    while (await reader.ReadAsync())
                    {
                        list.Add(new CustomerVM
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            Name = reader["Name"].ToString() ?? ""
                        });
                    }
                    return list;
                }
            }
        }

        public async Task<List<ProductVM>> GetProducts()
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("SELECT ID, Name, Price FROM tblProduct WHERE IsDeleted = 0 OR IsDeleted IS NULL", con);
                await con.OpenAsync();
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    var list = new List<ProductVM>();
                    while (await reader.ReadAsync())
                    {
                        list.Add(new ProductVM
                        {
                            ID = Convert.ToInt32(reader["ID"]),
                            Name = reader["Name"].ToString() ?? "",
                            Price = Convert.ToDecimal(reader["Price"])
                        });
                    }
                    return list;
                }
            }
        }

        public async Task<bool> IsInvoiceNoExists(string invoiceNo, int excludeId)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "SELECT COUNT(1) FROM tblInvoiceMst WHERE InvoiceNo = @InvoiceNo AND ID != @ExcludeId AND IsDeleted = 0";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@InvoiceNo", invoiceNo);
                cmd.Parameters.AddWithValue("@ExcludeId", excludeId);

                await con.OpenAsync();
                int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                return count > 0;
            }
        }

        private string ConvertToXML(List<InvoiceItemVM> items)
        {
            XElement xml = new XElement("Items");

            foreach (var item in items)
            {
                xml.Add(
                    new XElement("Item",
                        new XElement("ProductId", item.ProductId),
                        new XElement("Qty", item.Qty),
                        new XElement("Price", item.Price),
                        new XElement("Discount", item.Discount),
                        new XElement("NetAmount", item.NetAmount)
                    ));
            }

            return xml.ToString();
        }
    }
}
