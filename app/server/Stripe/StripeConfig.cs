namespace CubaTee.API.Stripe;

public record StripeConfig
{
    public required string PublishableKey { get; set; }
    public required string SecretKey { get; set; }
    public required string WebhookSecret { get; set; }
    public required string Domain { get; set; }
}
