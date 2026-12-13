using GamingStoreMVC.Data;
using GamingStoreMVC.Models;
using GamingStoreMVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamingStoreMVC.Controllers
{
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PayPalService _payPalService;

        public PaymentController(ApplicationDbContext context, PayPalService payPalService)
        {
            _context = context;
            _payPalService = payPalService;
        }

        // GET: /Payment/Checkout?productId=1
        [HttpGet]
        public async Task<IActionResult> Checkout(int? productId)
        {
            var model = new PayPalPaymentViewModel
            {
                PayerEmail = User.Identity?.Name ?? "gamer@gamingstore.ro",
                Currency = "EUR"
            };

            if (TempData["CheckoutProductName"] is string summaryName &&
                TempData["CheckoutAmountEur"] is string amountStr &&
                decimal.TryParse(amountStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal parsedEur))
            {
                model.ProductId = TempData["CheckoutProductId"] is int pid ? pid : 0;
                model.ProductName = summaryName;
                model.Amount = parsedEur;
                return View(model);
            }

            if (productId.HasValue)
            {
                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId.Value);
                if (product != null)
                {
                    model.ProductId = product.Id;
                    model.ProductName = product.Name;
                    model.Amount = product.Price.HasValue && product.Price.Value > 0
                        ? Math.Round(product.Price.Value / 5m, 2)
                        : 49.99m;
                }
            }
            else
            {
                model.ProductId = 101;
                model.ProductName = "Pachet Periferice Gaming RGB";
                model.Amount = 89.99m;
            }

            return View(model);
        }

        // POST: /Payment/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(PayPalPaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var processedModel = await _payPalService.CreateOrderAsync(model);
            return View(processedModel);
        }
    }
}