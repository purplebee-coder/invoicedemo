namespace DemoMVCInvoice.Models
{
    public class InvoiceItemVM
    {
        public int ProductId { get; set; }

        public string? ProductName { get; set; }

        public decimal Qty { get; set; }

        public decimal Price { get; set; }

        public decimal Discount { get; set; }

        public decimal NetAmount { get; set; }
    }
}
