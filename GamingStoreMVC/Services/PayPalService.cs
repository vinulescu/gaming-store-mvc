using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GamingStoreMVC.Models;

namespace GamingStoreMVC.Services
{
    public class PayPalService
    {
        private readonly HttpClient _httpClient;

        public PayPalService()
        {
            // Folosim un handler mockup care simulează endpoint-ul https://api-m.sandbox.paypal.com/v2/checkout/orders
            _httpClient = new HttpClient(new PayPalMockHttpMessageHandler())
            {
                BaseAddress = new Uri("https://api-m.sandbox.paypal.com")
            };
        }

        public async Task<PayPalPaymentViewModel> CreateOrderAsync(PayPalPaymentViewModel model)
        {
            // 1. Construim payload-ul oficial PayPal Orders API v2
            var payPalOrderPayload = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        reference_id = $"PROD-{model.ProductId}",
                        description = $"Achizitie GamingStoreMVC: {model.ProductName}",
                        amount = new
                        {
                            currency_code = model.Currency,
                            value = model.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                        }
                    }
                },
                payer = new
                {
                    email_address = model.PayerEmail
                },
                application_context = new
                {
                    brand_name = "GamingStoreMVC",
                    landing_page = "LOGIN",
                    user_action = "PAY_NOW",
                    return_url = "https://localhost:7274/Payment/Success",
                    cancel_url = "https://localhost:7274/Payment/Cancel"
                }
            };

            string requestJson = JsonSerializer.Serialize(payPalOrderPayload, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            // 2. Construim cererea HTTP POST către PayPal
            var request = new HttpRequestMessage(HttpMethod.Post, "/v2/checkout/orders");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "A21AAJ_MOCK_SANDBOX_ACCESS_TOKEN_GAMINGSTORE");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

            // 3. Trimitem cererea și primim răspunsul de la procesator
            HttpResponseMessage response = await _httpClient.SendAsync(request);
            string responseJson = await response.Content.ReadAsStringAsync();

            using JsonDocument doc = JsonDocument.Parse(responseJson);
            string orderId = doc.RootElement.GetProperty("id").GetString() ?? "N/A";
            string status = doc.RootElement.GetProperty("status").GetString() ?? "UNKNOWN";

            model.IsProcessed = true;
            model.TransactionId = orderId;
            model.PaymentStatus = status;
            model.RawRequestJson = requestJson;
            model.RawResponseJson = responseJson;

            return model;
        }
    }

    // Handler HTTP mockup care interceptează cererea POST către PayPal și returnează un răspuns JSON autentic PayPal v2
    public class PayPalMockHttpMessageHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string incomingBody = request.Content != null
                ? await request.Content.ReadAsStringAsync(cancellationToken)
                : "{}";

            using var incomingDoc = JsonDocument.Parse(incomingBody);
            string amountValue = incomingDoc.RootElement
                .GetProperty("purchase_units")[0]
                .GetProperty("amount")
                .GetProperty("value")
                .GetString() ?? "0.00";

            string currencyCode = incomingDoc.RootElement
                .GetProperty("purchase_units")[0]
                .GetProperty("amount")
                .GetProperty("currency_code")
                .GetString() ?? "EUR";

            string generatedPayPalOrderId = "PAYID-" + Guid.NewGuid().ToString("N")[..12].ToUpper();

            var mockPayPalResponse = new
            {
                id = generatedPayPalOrderId,
                status = "COMPLETED",
                create_time = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                purchase_units = new[]
                {
                    new
                    {
                        amount = new
                        {
                            currency_code = currencyCode,
                            value = amountValue
                        }
                    }
                },
                links = new[]
                {
                    new
                    {
                        href = $"https://api-m.sandbox.paypal.com/v2/checkout/orders/{generatedPayPalOrderId}",
                        rel = "self",
                        method = "GET"
                    },
                    new
                    {
                        href = $"https://www.sandbox.paypal.com/checkoutnow?token={generatedPayPalOrderId}",
                        rel = "approve",
                        method = "GET"
                    }
                }
            };

            string responseJson = JsonSerializer.Serialize(mockPayPalResponse, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            };
        }
    }
}