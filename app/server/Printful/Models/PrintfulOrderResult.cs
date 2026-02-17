using System.Text.Json.Serialization;

namespace CubaTee.API.Printful.Models;

public record PrintfulOrderResult
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("external_id")] public string ExternalId { get; set; } = default!;
    [JsonPropertyName("status")] public string Status { get; set; } = default!;
}