namespace TransactionWorkflow.Payments;

/// <summary>
/// Application boundary for creating a priced purchase and hosted checkout.
/// The caller must supply AccountId from its authenticated server-side identity.
/// </summary>
public sealed class PurchaseService(
    IProductCatalog catalog,
    IPaymentProvider provider,
    IPurchaseStore store)
{
    public async Task<Purchase> CreateAsync(
        PurchaseRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequired(request.AccountId, nameof(request.AccountId));
        ValidateRequired(request.ProductId, nameof(request.ProductId));
        ValidateRequired(request.IdempotencyKey, nameof(request.IdempotencyKey));

        if (request.IdempotencyKey.Length > 128)
        {
            throw new ArgumentException("Idempotency key must be 128 characters or fewer.", nameof(request));
        }

        var price = catalog.FindById(request.ProductId)
            ?? throw new ProductNotFoundException(request.ProductId);

        if (price.AmountMinor <= 0)
        {
            throw new InvalidOperationException("Catalog prices must be greater than zero.");
        }

        if (price.Currency.Length != 3 || price.Currency.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new InvalidOperationException("Catalog currency must be a three-letter ISO code.");
        }

        var candidate = new Purchase(
            PurchaseId: Guid.NewGuid().ToString("N"),
            AccountId: request.AccountId,
            ProductId: price.ProductId,
            IdempotencyKey: request.IdempotencyKey,
            AmountMinor: price.AmountMinor,
            Currency: price.Currency.ToUpperInvariant(),
            Status: PurchaseStatus.CheckoutPending,
            ProviderReference: null,
            CheckoutUrl: null);

        var purchase = await store.ReserveAsync(candidate, cancellationToken);

        if (purchase.AccountId != request.AccountId || purchase.IdempotencyKey != request.IdempotencyKey)
        {
            throw new InvalidOperationException("Purchase store returned a record for a different request.");
        }

        if (purchase.ProductId != request.ProductId)
        {
            throw new IdempotencyConflictException(request.IdempotencyKey);
        }

        if (purchase.Status == PurchaseStatus.CheckoutReady)
        {
            return purchase;
        }

        var checkout = await provider.CreateCheckoutAsync(
            new ProviderCheckoutRequest(
                PurchaseId: purchase.PurchaseId,
                ProductId: purchase.ProductId,
                AmountMinor: purchase.AmountMinor,
                Currency: purchase.Currency,
                IdempotencyKey: purchase.PurchaseId),
            cancellationToken);

        if (string.IsNullOrWhiteSpace(checkout.ProviderReference)
            || !checkout.CheckoutUrl.IsAbsoluteUri
            || checkout.CheckoutUrl.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Provider returned an invalid checkout result.");
        }

        return await store.MarkCheckoutReadyAsync(
            purchase.PurchaseId,
            checkout.ProviderReference,
            checkout.CheckoutUrl,
            cancellationToken);
    }

    private static void ValidateRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }
    }
}
