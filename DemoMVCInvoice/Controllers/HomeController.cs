using DemoMVCInvoice.Models;
using DemoMVCInvoice.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DemoMVCInvoice.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IInvoiceService _invoiceService;

        public HomeController(ILogger<HomeController> logger, IInvoiceService invoiceService)
        {
            _logger = logger;
            _invoiceService = invoiceService;
        }

        public async Task<IActionResult> Index()
        {
            var invoices = await _invoiceService.GetInvoiceList();
            return View(invoices);
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomers()
        {
            var customers = await _invoiceService.GetCustomers();
            return Json(customers);
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts()
        {
            var products = await _invoiceService.GetProducts();
            return Json(products);
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var invoice = await _invoiceService.GetInvoiceById(id);
            if (invoice == null)
            {
                return NotFound(new { message = "Invoice not found." });
            }
            return Json(invoice);
        }

        [HttpPost]
        public async Task<IActionResult> Save([FromBody] InvoiceVM model)
        {
            try
            {
                if (model == null || string.IsNullOrWhiteSpace(model.InvoiceNo))
                {
                    return Json(new { success = false, message = "Invalid invoice data." });
                }

                if (await _invoiceService.IsInvoiceNoExists(model.InvoiceNo, model.ID))
                {
                    return Json(new { success = false, message = "Duplicate Invoice Number! This invoice number already exists." });
                }

                if (model.ID > 0)
                {
                    await _invoiceService.UpdateInvoice(model);
                    return Json(new { success = true, message = "Invoice updated successfully!" });
                }
                else
                {
                    await _invoiceService.SaveInvoice(model);
                    return Json(new { success = true, message = "Invoice saved successfully!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _invoiceService.DeleteInvoice(id);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting invoice: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

    }
}
