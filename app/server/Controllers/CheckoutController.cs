using CubaTee.API.Cart.Models;
using CubaTee.API.Merchandise;
using CubaTee.API.Printful;
using CubaTee.API.Printful.Models;
using CubaTee.API.Stripe;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace CubaTee.API.Controllers;

public record Result<T>
{
    public required bool IsSuccessful { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class CheckoutController(
    IOptions<StripeConfig> config,
    IStripeService stripeService,
    IPrintfulService fullfilmentService,
    IMerchandiseRepository merchandiseRepository,
    ILogger<CheckoutController> logger) : ControllerBase
{
    [HttpPost("/start-stripe-checkout")]
    public async Task<IResult> StartCheckout([FromBody] ClientCart cart)
    {
        List<CartItem> items = [];

        foreach (var shirt in cart.Shirts)
        {
            var merchandise = await merchandiseRepository.GetById(shirt.MerchandiseId);
            if (merchandise == null)
            {
                logger.LogError("Merchandise does not exist in our systems. [MerchandiseId={id}]", shirt.MerchandiseId);
                return Results.BadRequest(new Result<string>()
                {
                    IsSuccessful = false,
                    ErrorMessage = "Sorry, one of the items you selected is currently out of stock!"
                });
            }

            items.Add(new(merchandise, shirt.Quantity));
        }

        var session = await stripeService.CreateCheckoutSession(items);
        return Results.Ok(new { url = session.Url });
    }

    [HttpPost("/complete-stripe-checkout")]
    public async Task<IActionResult> CompleteCheckout()
    {
        Event stripeEvent;

        try
        {
            string json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
            stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                config.Value.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException e)
        {
            logger.LogError("⚠️ Webhook error: {exception}", e);
            return BadRequest();
        }

        switch (stripeEvent.Type)
        {
            case "checkout.session.completed": if (stripeEvent.Data.Object is Session session) await HandleOrderConfirmation(session); break;
            case "invoice.payment_failed": if (stripeEvent.Data.Object is Invoice invoice) await HandlePaymentFailure(invoice); break;
            default: logger.LogWarning("ℹ️ Unhandled Stripe event type: {type}", stripeEvent.Type); break;
        }

        return Ok();
    }

    [HttpPost("/fulfill-printful-order")]
    public async Task<IActionResult> FulfillOrder()
    {
        return Ok();
    }

    private async Task HandleOrderConfirmation(Session? session)
    {
        Session mockSession = new()
        {
            Id = "cs_test_1234567890",
            Object = "checkout.session",
            AllowPromotionCodes = true,
            AmountSubtotal = 1000,
            AmountTotal = 1200,
            BillingAddressCollection = "required",
            CancelUrl = "https://example.com/cancel",
            ClientReferenceId = "client_123",
            ClientSecret = "cs_test_secret_abc",
            Created = DateTime.UtcNow,
            Currency = "usd",
            CustomerEmail = "customer@example.com",
            Locale = "en",
            Livemode = false,
            Mode = "payment",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            CustomerId = "cus_test_abc",
            InvoiceId = "in_123456",
            PaymentIntentId = "pi_123456",
            Status = "complete", // Optional: some versions include status
            Metadata = new Dictionary<string, string>
            {
                { "order_id", "order_789" }
            }
        };

        var order = new PrintfulOrderRequest
        {
            ExternalId = session.Metadata?["order_id"] ?? session.Id,
            Recipient = new PrintfulRecipient
            {
                Name = $"{session.CustomerDetails.Name}",
                Address1 = session.CustomerDetails.Address?.Line1 ?? "Unknown",
                City = session.CustomerDetails.Address?.City ?? "Unknown",
                StateCode = session.CustomerDetails.Address?.State ?? "Unknown",
                CountryCode = session.CustomerDetails.Address?.Country ?? "US",
                Zip = session.CustomerDetails.Address?.PostalCode ?? "00000"
            },
            Items = session.LineItems?.Data?.Select(lineItem => new PrintfulOrderItem
            {
                //VariantId = lineItem.Price.Product, // <-- You need to map to your own VariantId logic
                //Quantity = (int)(lineItem.Quantity ?? 1),
                //RetailPrice = (lineItem.AmountTotal ?? 0) / 100m,
                Name = lineItem.Description ?? lineItem.Price?.Nickname ?? "Product"
            }).ToList() ?? new List<PrintfulOrderItem>()
        };

        await fullfilmentService.CreateOrder(order);
    }

    private Task HandlePaymentFailure(Invoice invoice)
    {
        return Task.CompletedTask;
    }
}