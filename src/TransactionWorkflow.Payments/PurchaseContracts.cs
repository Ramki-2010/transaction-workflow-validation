namespace TransactionWorkflow.Payments;

public sealed record PurchaseRequest(
    string AccountId,
    string ProductId,
    string IdempotencyKey);

public sealed record ProductPrice(
    string ProductId,
    long AmountMinor,
    string Currency);

public enum PurchaseStatus
{
    CheckoutPending,
    CheckoutReady
}

public sealed record Purchase(
    string PurchaseId,
    string AccountId,
    string ProductId,
    string IdempotencyKey,
    long AmountMinor,
    string Currency,
    PurchaseStatus Status,
    string? ProviderReference,
    Uri? CheckoutUrl);

public sealed record ProviderCheckoutRequest(
    string PurchaseId,
    string ProductId,
    long AmountMinor,
    string Currency,
    string IdempotencyKey);

public sealed record ProviderCheckout(
    string ProviderReference,
    Uri CheckoutUrl);

public interface IProductCatalog
{
    ProductPrice? FindById(string productId);
}

public interface IPaymentProvider
{
    Task<ProviderCheckout> CreateCheckoutAsync(
        ProviderCheckoutRequest request,
        CancellationToken cancellationToken);
}

public interface IPurchaseStore
{
    // Implementations must enforce uniqueness for (accountId, idempotencyKey).
    // If a key already exists, return its original purchase without replacing it.
    Task<Purchase> ReserveAsync(Purchase candidate, CancellationToken cancellationToken);

    Task<Purchase> MarkCheckoutReadyAsync(
        string purchaseId,
        string providerReference,
        Uri checkoutUrl,
        CancellationToken cancellationToken);
}

public sealed class ProductNotFoundException(string productId)
    : Exception($"Product '{productId}' is not available.")
{
    public string ProductId { get; } = productId;
}

public sealed class IdempotencyConflictException(string idempotencyKey)
    : Exception($"Idempotency key '{idempotencyKey}' is already associated with a different product.")
{
    public string IdempotencyKey { get; } = idempotencyKey;
}
