namespace GamingStoreMVC.Models
{
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();

        public int TotalItems => Items.Sum(i => i.Quantity);
        public decimal TotalAmountLei => Items.Sum(i => i.Subtotal);
        public decimal EstimatedAmountEur => Math.Round(TotalAmountLei / 5m, 2);
    }
}