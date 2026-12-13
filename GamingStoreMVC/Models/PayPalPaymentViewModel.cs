using System.ComponentModel.DataAnnotations;

namespace GamingStoreMVC.Models
{
    public class PayPalPaymentViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Suma este obligatorie")]
        [Range(1, 100000, ErrorMessage = "Suma trebuie să fie cel puțin 1")]
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "EUR"; // PayPal suportă nativ EUR/USD (RON se convertește)

        [Required(ErrorMessage = "Email-ul plătitorului este obligatoriu")]
        [EmailAddress]
        public string PayerEmail { get; set; } = "client.test@personal.example.com";

        // Câmpuri pentru afișarea rezultatului call-ului (Request & Response)
        public bool IsProcessed { get; set; }
        public string? TransactionId { get; set; }
        public string? PaymentStatus { get; set; }
        public string? RawRequestJson { get; set; }
        public string? RawResponseJson { get; set; }
    }
}