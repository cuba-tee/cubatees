using CubaTee.API.Cart.Models;
using CubaTee.API.Merchandise;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Product = Stripe.Product;
using ProductService = Stripe.ProductService;

namespace CubaTee.API.Stripe;

public record StripeProductId(string Id);
public record StripeCheckoutId(string Id);
public record StripeSessionUrl(string Url);

public interface IStripeService
{
    /// <summary>
    /// List products available in Stripe.
    /// </summary>
    Task<List<Product>> GetProducts();

    /// <summary>
    /// Returns the checkout session IDs for checkouts that are complete.
    /// </summary>
    Task<List<StripeCheckoutId>> GetCheckoutIds(DateTime from, DateTime to);

    /// <summary>
    /// Initiate a checkout session. Returns the URL to that session.
    /// </summary>
    Task<StripeSessionUrl> CreateCheckoutSession(List<CartItem> cart);

    /// <summary>
    /// Creates a product in Stripe.
    /// </summary>
    Task<StripeProductId> CreateStripeProduct(MerchandiseItem item);
}

public class StripeService : IStripeService
{
    private readonly StripeClient _stripeClient;
    private readonly SessionService _sessionService;
    private readonly ProductService _productService;
    private readonly PriceService _priceService;

    public StripeService(IOptions<StripeConfig> config)
    {
        _stripeClient = new(config.Value.SecretKey);
        _sessionService = new(_stripeClient);
        _productService = new(_stripeClient);
        _priceService = new(_stripeClient);
    }

    public async Task<List<Product>> GetProducts()
    {
        List<Product> products = [];

        foreach (var product in await _productService.ListAsync())
        {
            products.Add(product);
        }

        return products;
    }

    public async Task<StripeSessionUrl> CreateCheckoutSession(List<CartItem> cart)
    {
        List<SessionLineItemOptions> stripeItems = [.. cart.Select(item => MapToStripeItem(item.Item, item.Quantity))];

        Session session = await _sessionService.CreateAsync(new SessionCreateOptions()
        {
            //AutomaticTax = new SessionAutomaticTaxOptions { Enabled = true },
            BillingAddressCollection = "required",
            ShippingAddressCollection = new SessionShippingAddressCollectionOptions
            {
                AllowedCountries = ["US"],
            },
            LineItems = stripeItems,
            Mode = "payment",
            SuccessUrl = "http://localhost:4242/success",
            CancelUrl = "http://localhost:4242/cancel",
        });

        return new(session.Url);
    }

    public async Task<List<StripeCheckoutId>> GetCheckoutIds(DateTime from, DateTime to)
    {
        var sessions = await _sessionService.ListAsync(new()
        {
            Status = "complete",
            Created = new DateRangeOptions
            {
                GreaterThanOrEqual = from,
                LessThanOrEqual = to
            }
        });

        return [.. sessions.Select(static x => new StripeCheckoutId(x.Id))];
    }

    private static SessionLineItemOptions MapToStripeItem(MerchandiseItem item, int quantity = 1)
    {
        List<string> images = [];

        if (!string.IsNullOrWhiteSpace(item.RegularImageUrl))
        {
            images.Add(item.RegularImageUrl);
        }

        return new SessionLineItemOptions
        {
            Quantity = quantity,
            PriceData = new SessionLineItemPriceDataOptions
            {
                UnitAmount = item.PriceInCents,
                Currency = item.Currency,
                ProductData = new SessionLineItemPriceDataProductDataOptions
                {
                    Name = item.Name,
                    Description = item.Description,
                    Images = [.. images]
                }
            },
        };
    }

    public async Task<StripeProductId> CreateStripeProduct(MerchandiseItem item)
    {
        Product product = await CreateProduct(item);
        Price price = await CreatePrice(item, product);
        return new(product.Id);
    }

    private async Task<Product> CreateProduct(MerchandiseItem item)
    {
        ProductCreateOptions productOptions = new()
        {
            Name = item.Name,
            Description = item.Description,
            Active = true,
            Images = [.. item.ImageUrls.Select(x => x.Url)],
            Metadata = new Dictionary<string, string>
            {
                { "MerchandiseItemId", item.Id.ToString() },
            }
        };

        return await _productService.CreateAsync(productOptions);
    }

    private async Task<Price> CreatePrice(MerchandiseItem item, Product product)
    {
        PriceCreateOptions priceOptions = new()
        {
            Product = product.Id,
            UnitAmount = item.PriceInCents,
            Currency = item.Currency,
        };

        return await _priceService.CreateAsync(priceOptions);
    }
}