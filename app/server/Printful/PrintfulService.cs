using CubaTee.API.Controllers;
using CubaTee.API.Merchandise;
using CubaTee.API.Printful.Models;
using CubaTee.API.Reconciliation;
using CubaTee.API.Utils;
using Microsoft.Extensions.Options;
using Stripe;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CubaTee.API.Printful;

public interface IPrintfulService
{
    Task<List<PrintfulProduct>> GetProducts(string? categoryId = null);
    //Task<PrintfulVariantWithProduct> GetVariant(int variantId);
    Task<Result<PrintfulProductLite>> CreateProduct(MerchandiseItem item);
    Task<bool> DoesOrderExist(string stripeExternalId);
    Task<Result<FullfilmentOrderResponse>> CreateOrder(PrintfulOrderRequest request);
}

public record FullfilmentOrderResponse
{
    public required int PrintfulId { get; set; }
    public required string StripeId { get; set; }
    public required string Status { get; set; }
}

public class PrintfulService : IPrintfulService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PrintfulService> _logger;
    private const string OrdersEndpoint = "/orders";

    public PrintfulService(
        IOptions<PrintfulConfig> config,
        IHttpClientFactory factory,
        ILogger<PrintfulService> logger)
    {
        _httpClient = factory.CreateClient();
        _httpClient.BaseAddress = new Uri(config.Value.ApiBaseUrl);
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", config.Value.ApiToken);
        _httpClient.DefaultRequestHeaders.Add("X-PF-Store-Id", config.Value.StoreId);
        _logger = logger;
    }

    public async Task<List<PrintfulProduct>> GetProducts(string? categoryId = null)
    {
        var query = string.IsNullOrWhiteSpace(categoryId) ? "" : $"?category_id={Uri.EscapeDataString(categoryId)}";
        var response = await _httpClient.GetAsync($"/store/products{query}");
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Error while fetching printful products: [Error={e}]", error);
            throw new Exception($"Failed to fetch Printful products: {error}");
        }

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var result = doc.RootElement.GetProperty("result");

        List<PrintfulProduct> products = [];
        foreach (var product in result.EnumerateArray())
        {
            products.Add(MapProduct(product));
        }

        return products;
    }

    //public async Task<PrintfulVariantWithProduct> GetVariant(int variantId)
    //{
    //    var response = await _httpClient.GetAsync($"/variants/{variantId}");
    //    if (!response.IsSuccessStatusCode)
    //    {
    //        var error = await response.Content.ReadAsStringAsync();
    //        throw new Exception($"Failed to fetch variant {variantId}: {error}");
    //    }

    //    var json = await response.Content.ReadAsStringAsync();
    //    using var doc = JsonDocument.Parse(json);
    //    var result = doc.RootElement.GetProperty("result");

    //    var product = result.GetProperty("product");
    //    var variant = result.GetProperty("variant");

    //    PrintfulProduct productSummary = MapProduct(product);
    //    //PrintfulVariant variantDetails = new()
    //    //{
    //    //    Id = variant.GetProperty("id").GetInt32(),
    //    //    ProductId = variant.GetProperty("product_id").GetInt32(),
    //    //    Name = variant.GetProperty("name").GetString()!,
    //    //    Size = variant.GetProperty("size").GetString()!,
    //    //    Color = variant.GetProperty("color").GetString()!,
    //    //    ColorCode = variant.GetProperty("color_code").GetString()!,
    //    //    ColorCode2 = variant.GetProperty("color_code2").GetString()!,
    //    //    Image = variant.GetProperty("image").GetString()!,
    //    //    Price = variant.GetProperty("price").GetString()!,
    //    //    InStock = variant.GetProperty("in_stock").GetBoolean()
    //    //};

    //    return new PrintfulVariantWithProduct
    //    {
    //        //Variant = variantDetails,
    //        Product = productSummary
    //    };
    //}

    private static PrintfulProduct MapProduct(JsonElement product)
    {
        return new()
        {
            Id = product.GetProperty("id").GetInt32(),
            MainCategoryId = product.GetProperty("main_category_id").GetInt32(),
            Type = product.GetProperty("type").GetString()!,
            TypeName = product.GetProperty("type_name").GetString()!,
            Title = product.GetProperty("title").GetString()!,
            Brand = product.GetProperty("brand").GetString()!,
            Model = product.GetProperty("model").GetString()!,
            Image = product.GetProperty("image").GetString()!,
            VariantCount = product.GetProperty("variant_count").GetInt32(),
            Currency = product.GetProperty("currency").GetString()!,
            IsDiscontinued = product.GetProperty("is_discontinued").GetBoolean(),
            AvgFulfillmentTime = product.TryGetProperty("avg_fulfillment_time", out var aft) && aft.ValueKind == JsonValueKind.Number ? aft.GetDouble() : null,
            Description = product.GetProperty("description").GetString()!,
            OriginCountry = product.GetProperty("origin_country").GetString()
        };
    }

    public async Task<Result<PrintfulProductLite>> CreateProduct(MerchandiseItem item)
    {
        CreatePrintfulProductRequest request = new()
        {
            SyncProduct = new SyncProduct
            {
                ExternalId = $"{item.Id}",
                Name = item.Name,
                //Thumbnail = "http://your-domain.com/path/to/thumbnail.png",
            },
            SyncVariants = MapToPrintfulVariants(item)
        };

        var payload = JsonSerializer.Serialize(request, SerializationConfig.Default);
        var response = await _httpClient.PostAsJsonAsync("/store/products", payload);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Printful product creation failed: {error}");
        }

        var product = await response.Content.ReadFromJsonAsync<PrintfulResult<PrintfulProductLite>>();
        if (product == null)
        {
            return new Result<PrintfulProductLite>()
            {
                IsSuccessful = false,
                ErrorMessage = "Serialization Error"
            };
        }

        return new Result<PrintfulProductLite>()
        {
            IsSuccessful = true,
            Data = product.Result
        };
    }

    public async Task<Result<FullfilmentOrderResponse>> CreateOrder(PrintfulOrderRequest request)
    {
        HttpResponseMessage response = await _httpClient.PostAsJsonAsync(OrdersEndpoint, request);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Error while sending request to Printful: [Error={e}]", error);
            return new Result<FullfilmentOrderResponse>()
            {
                IsSuccessful = false,
                ErrorMessage = "Network Error",
                Data = new()
                {
                    PrintfulId = -1,
                    StripeId = request.ExternalId,
                    Status = "Unknown"
                }
            };
        }

        var wrapper = await response.Content.ReadFromJsonAsync<PrintfulResult<CreateOrderResponse>>();
        if (wrapper is null)
        {
            _logger.LogError("Error while deserializing response from Printful.");
            return new Result<FullfilmentOrderResponse>()
            {
                IsSuccessful = false,
                ErrorMessage = "Serialization Error",
                Data = new FullfilmentOrderResponse()
                {
                    PrintfulId = -1,
                    StripeId = request.ExternalId,
                    Status = "Incomplete"
                }
            };
        }

        return new Result<FullfilmentOrderResponse>()
        {
            IsSuccessful = true,
            Data = new FullfilmentOrderResponse()
            {
                PrintfulId = wrapper.Result.Order.Id,
                StripeId = wrapper.Result.Order.ExternalId,
                Status = wrapper.Result.Order.Status,
            }
        };
    }

    public async Task<bool> DoesOrderExist(string stripeExternalId)
    {
        var url = $"https://api.printful.com/orders?external_id={stripeExternalId}";
        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var content = await response.Content.ReadAsStringAsync();
        var printfulResponse = JsonSerializer.Deserialize<PrintfulOrdersResponse>(content, SerializationConfig.Default);
        return printfulResponse?.Result?.Any() ?? false;
    }

    public static List<SyncVariant> MapToPrintfulVariants(MerchandiseItem item)
    {
        List<SyncVariant> result = [];

        foreach (var variant in item.Variants)
        {
            var variantImage = !string.IsNullOrEmpty(variant.ImageUrl) 
                ? variant.ImageUrl 
                : item.RegularImageUrl;

            SyncVariant syncVariant = new()
            {
                Sku = variant.Sku,
                ExternalId = $"{variant.Id}",
                VariantId = variant.Id,
                RetailPrice = (item.PriceInCents / 100.0m).ToString("0.00"),
                AvailabilityStatus = "active",
                Files =
                [
                    new VariantFile
                    {
                        Type = "default",
                        Url = variantImage,
                        Filename = "shirt1.png",
                        Visible = true,
                        Options =
                        [
                            //new VariantOption { Id = "template_type", Value = "native" }
                        ]
                    }
                ],
                Options =
                [
                    //new VariantOption { Id = "embroidery_type", Value = "flat" }
                ],
            };

            result.Add(syncVariant);
        }

        return result;
    }
}

public record PrintfulProduct
{
    public int Id { get; set; }
    public int MainCategoryId { get; set; }
    public string Type { get; set; } = default!;
    public string TypeName { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Brand { get; set; } = default!;
    public string Model { get; set; } = default!;
    public string Image { get; set; } = default!;
    public int VariantCount { get; set; }
    public string Currency { get; set; } = default!;
    public bool IsDiscontinued { get; set; }
    public double? AvgFulfillmentTime { get; set; }
    public string Description { get; set; } = default!;
    public string? OriginCountry { get; set; }
}

//public record PrintfulVariantWithProduct
//{
//    public PrintfulVariant Variant { get; set; } = default!;
//    public PrintfulProduct Product { get; set; } = default!;
//}

public record PrintfulResult<T>
{
    [JsonPropertyName("code")] public int? Code { get; set; }
    [JsonPropertyName("result")] public T Result { get; set; } = default!;
}

public class PrintfulProductLite
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("external_id")] public string ExternalId { get; set; } = default!;
    [JsonPropertyName("name")] public string Name { get; set; } = default!;
    [JsonPropertyName("variants")] public int Variants { get; set; }
    [JsonPropertyName("synced")] public int Synced { get; set; }
    [JsonPropertyName("thumbnail_url")] public string ThumbnailUrl { get; set; } = default!;
    [JsonPropertyName("is_ignored")] public bool IsIgnored { get; set; }
}

public class CreatePrintfulProductRequest
{
    [JsonPropertyName("sync_product")] public SyncProduct SyncProduct { get; set; } = default!;
    [JsonPropertyName("sync_variants")] public List<SyncVariant> SyncVariants { get; set; } = [];
}

public class SyncProduct
{
    [JsonPropertyName("external_id")] public string ExternalId { get; set; } = default!;
    [JsonPropertyName("name")] public string Name { get; set; } = default!;
    [JsonPropertyName("thumbnail")] public string Thumbnail { get; set; } = default!;
    [JsonPropertyName("is_ignored")] public bool IsIgnored { get; set; }
}

public class SyncVariant
{
    [JsonPropertyName("external_id")] public string ExternalId { get; set; } = default!;
    [JsonPropertyName("variant_id")] public int VariantId { get; set; }
    [JsonPropertyName("retail_price")] public string RetailPrice { get; set; } = default!;
    [JsonPropertyName("is_ignored")] public bool IsIgnored { get; set; }
    [JsonPropertyName("sku")] public string Sku { get; set; } = default!;
    [JsonPropertyName("files")] public List<VariantFile> Files { get; set; } = [];
    [JsonPropertyName("options")] public List<VariantOption> Options { get; set; } = [];
    [JsonPropertyName("availability_status")] public string AvailabilityStatus { get; set; } = "active";
}

public class VariantFile
{
    [JsonPropertyName("type")] public string Type { get; set; } = "default";
    [JsonPropertyName("url")] public string Url { get; set; } = default!;
    [JsonPropertyName("options")] public List<VariantOption> Options { get; set; } = [];
    [JsonPropertyName("filename")] public string Filename { get; set; } = default!;
    [JsonPropertyName("visible")] public bool Visible { get; set; }
}

public class VariantOption
{
    [JsonPropertyName("id")] public string Id { get; set; } = default!;
    [JsonPropertyName("value")] public string Value { get; set; } = default!;
}