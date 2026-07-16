namespace DemoMVCInvoice.Models
{
    public class InvoiceVM
    {
        public int ID { get; set; }

        public string InvoiceNo { get; set; }

        public DateTime InvoiceDate { get; set; }

        public int CustomerId { get; set; }

        public string? CustomerName { get; set; }

        public decimal TotalAmount { get; set; }

        public List<InvoiceItemVM> Items { get; set; } = new List<InvoiceItemVM>();
    }
}
