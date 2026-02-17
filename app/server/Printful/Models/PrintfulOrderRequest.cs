using System.Text.Json.Serialization;

namespace CubaTee.API.Printful.Models;

public record PrintfulOrderRequest
{
    [JsonPropertyName("external_id")]
    public string ExternalId { get; set; } = default!;
    public PrintfulRecipient Recipient { get; set; } = default!;
    public List<PrintfulOrderItem> Items { get; set; } = default!;
}