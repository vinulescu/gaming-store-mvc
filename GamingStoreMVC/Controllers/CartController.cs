using System.Text.Json;
using GamingStoreMVC.Data;
using GamingStoreMVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamingStoreMVC.Controllers
{
    public class CartController : Controller
    {
        private const string CartSessionKey = "GamingStore_Cart";
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        private List<CartItem> GetCartItems()
        {
            var json = HttpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(json))
            {
                return new List<CartItem>();
            }

            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }

        private void SaveCartItems(List<CartItem> items)
        {
            var json = JsonSerializer.Serialize(items);
            HttpContext.Session.SetString(CartSessionKey, json);
        }

        // GET: /Cart
        public IActionResult Index()
        {
            var vm = new CartViewModel
            {
                Items = GetCartItems()
            };
            return View(vm);
        }

        // POST: /Cart/Add/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int id, int quantity = 1)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            if (product.Stock <= 0)
            {
                TempData["CartMessage"] = $"Produsul \"{product.Name}\" nu este pe stoc.";
                return RedirectToAction("Index", "Products");
            }

            var items = GetCartItems();
            var existing = items.FirstOrDefault(i => i.ProductId == product.Id);
            decimal price = product.Price ?? 0m;

            if (existing != null)
            {
                int newQty = Math.Min(existing.Quantity + quantity, product.Stock);
                existing.Quantity = newQty;
                existing.MaxStock = product.Stock;
                existing.UnitPrice = price;
            }
            else
            {
                items.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    CategoryName = product.Category?.Name,
                    UnitPrice = price,
                    Quantity = Math.Min(Math.Max(1, quantity), product.Stock),
                    MaxStock = product.Stock
                });
            }

            SaveCartItems(items);
            TempData["CartMessage"] = $"\"{product.Name}\" a fost adăugat în coș.";
            return RedirectToAction("Index", "Products");
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(int productId, int delta)
        {
            var items = GetCartItems();
            var item = items.FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                int updated = item.Quantity + delta;
                if (updated <= 0)
                {
                    items.Remove(item);
                }
                else
                {
                    item.Quantity = Math.Min(updated, item.MaxStock > 0 ? item.MaxStock : updated);
                }
                SaveCartItems(items);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var items = GetCartItems();
            items.RemoveAll(i => i.ProductId == productId);
            SaveCartItems(items);
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartSessionKey);
            return RedirectToAction(nameof(Index));
        }

        // GET: /Cart/ProceedToPayPal
        public IActionResult ProceedToPayPal()
        {
            var items = GetCartItems();
            if (!items.Any())
            {
                return RedirectToAction(nameof(Index));
            }

            decimal totalLei = items.Sum(i => i.Subtotal);
            decimal amountEur = totalLei > 0 ? Math.Round(totalLei / 5m, 2) : 10.00m;
            string summaryNames = items.Count == 1
                ? $"{items[0].ProductName} (x{items[0].Quantity})"
                : $"Comandă ({items.Sum(i => i.Quantity)} produse)";

            TempData["CheckoutProductId"] = items.First().ProductId;
            TempData["CheckoutProductName"] = summaryNames;
            TempData["CheckoutAmountEur"] = amountEur.ToString(System.Globalization.CultureInfo.InvariantCulture);

            return RedirectToAction("Checkout", "Payment");
        }
    }
}