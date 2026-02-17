using System.Text.Json.Serialization;

namespace CubaTee.API.Printful.Models;

public record CreateOrderResponse
{
    [JsonPropertyName("order")]
    public PrintfulOrderResult Order { get; set; } = default!;
}