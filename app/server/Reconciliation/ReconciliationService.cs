using CubaTee.API.Printful;
using CubaTee.API.Stripe;

namespace CubaTee.API.Reconciliation;

public class ReconciliationService(
    IStripeService paymentProcessor,
    IPrintfulService fullfilmentService)
{
    public async Task<List<string>> Reconcile(DateTime from, DateTime to)
    {
        List<string> unfulfilledOrders = [];

        foreach (var checkoutSession in await paymentProcessor.GetCheckoutIds(from, to))
        {
            if (!await fullfilmentService.DoesOrderExist(checkoutSession.Id))
            {
                unfulfilledOrders.Add(checkoutSession.Id);
            }
        }

        return unfulfilledOrders;
    }
}

// Model for deserializing Printful order list response:
public class PrintfulOrdersResponse
{
    public List<PrintfulOrder> Result { get; set; }
}

public class PrintfulOrder
{
    public string ExternalId { get; set; }
    public string Status { get; set; }
    // other relevant fields...
}