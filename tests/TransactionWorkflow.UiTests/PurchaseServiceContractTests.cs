using TransactionWorkflow.Payments;

namespace TransactionWorkflow.UiTests;

[TestFixture]
public sealed class PurchaseServiceContractTests
{
    [Test]
    [Category("PaymentContract")]
    public async Task CreateAsync_UsesCatalogPriceAndReturnsHostedCheckout()
    {
        var fixture = new PurchaseFixture();
        var purchase = await fixture.Service.CreateAsync(
            new PurchaseRequest("account-1", "analysis-report", "request-001"));

        Assert.Multiple(() =>
        {
            Assert.That(purchase.Status, Is.EqualTo(PurchaseStatus.CheckoutReady));
            Assert.That(purchase.AmountMinor, Is.EqualTo(49900));
            Assert.That(purchase.Currency, Is.EqualTo("INR"));
            Assert.That(purchase.CheckoutUrl!.AbsoluteUri, Is.EqualTo("https://checkout.example/session-1"));
            Assert.That(fixture.Provider.LastRequest!.AmountMinor, Is.EqualTo(49900));
            Assert.That(fixture.Provider.LastRequest.Currency, Is.EqualTo("INR"));
        });
    }

    [Test]
    [Category("PaymentContract")]
    public async Task CreateAsync_RetryWithSameKey_ReusesExistingCheckout()
    {
        var fixture = new PurchaseFixture();
        var request = new PurchaseRequest("account-1", "analysis-report", "request-002");

        var first = await fixture.Service.CreateAsync(request);
        var retry = await fixture.Service.CreateAsync(request);

        Assert.That(retry, Is.EqualTo(first));
        Assert.That(fixture.Provider.CallCount, Is.EqualTo(1));
    }

    [Test]
    [Category("PaymentContract")]
    public void CreateAsync_UnknownProduct_RejectsBeforeCallingProvider()
    {
        var fixture = new PurchaseFixture();

        Assert.ThrowsAsync<ProductNotFoundException>(async () =>
            await fixture.Service.CreateAsync(
                new PurchaseRequest("account-1", "not-in-catalog", "request-003")));

        Assert.That(fixture.Provider.CallCount, Is.Zero);
    }

    [Test]
    [Category("PaymentContract")]
    public async Task CreateAsync_ReusedKeyForDifferentProduct_RejectsConflict()
    {
        var fixture = new PurchaseFixture(includeSecondProduct: true);
        await fixture.Service.CreateAsync(
            new PurchaseRequest("account-1", "analysis-report", "request-004"));

        Assert.ThrowsAsync<IdempotencyConflictException>(async () =>
            await fixture.Service.CreateAsync(
                new PurchaseRequest("account-1", "premium-export", "request-004")));

        Assert.That(fixture.Provider.CallCount, Is.EqualTo(1));
    }

    [Test]
    [Category("PaymentContract")]
    public async Task CreateAsync_ProviderFailure_CanRetryReservedPurchase()
    {
        var fixture = new PurchaseFixture();
        fixture.Provider.FailNextCall = true;
        var request = new PurchaseRequest("account-1", "analysis-report", "request-005");

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await fixture.Service.CreateAsync(request));

        var retry = await fixture.Service.CreateAsync(request);

        Assert.That(retry.Status, Is.EqualTo(PurchaseStatus.CheckoutReady));
        Assert.That(fixture.Provider.CallCount, Is.EqualTo(2));
        Assert.That(fixture.Provider.LastRequest!.PurchaseId, Is.EqualTo(retry.PurchaseId));
    }

    private sealed class PurchaseFixture(bool includeSecondProduct = false)
    {
        private readonly FakePurchaseStore _store = new();

        public FakePaymentProvider Provider { get; } = new();

        public PurchaseService Service { get; } = CreateService(includeSecondProduct, _store, null!);

        private static PurchaseService CreateService(
            bool includeSecondProduct,
            FakePurchaseStore store,
            FakePaymentProvider? provider)
        {
            var products = new List<ProductPrice>
            {
                new("analysis-report", 49900, "inr")
            };

            if (includeSecondProduct)
            {
                products.Add(new ProductPrice("premium-export", 79900, "INR"));
            }

            var actualProvider = provider ?? new FakePaymentProvider();
            return new PurchaseService(new FakeProductCatalog(products), actualProvider, store);
        }
    }

    private sealed class FakeProductCatalog(IEnumerable<ProductPrice> products) : IProductCatalog
    {
        private readonly Dictionary<string, ProductPrice> _products =
            products.ToDictionary(product => product.ProductId, StringComparer.Ordinal);

        public ProductPrice? FindById(string productId) =>
            _products.GetValueOrDefault(productId);
    }

    private sealed class FakePurchaseStore : IPurchaseStore
    {
        private readonly object _sync = new();
        private readonly Dictionary<(string AccountId, string Key), Purchase> _purchases = new();

        public Task<Purchase> ReserveAsync(Purchase candidate, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_sync)
            {
                var key = (candidate.AccountId, candidate.IdempotencyKey);
                if (_purchases.TryGetValue(key, out var existing))
                {
                    return Task.FromResult(existing);
                }

                _purchases.Add(key, candidate);
                return Task.FromResult(candidate);
            }
        }

        public Task<Purchase> MarkCheckoutReadyAsync(
            string purchaseId,
            string providerReference,
            Uri checkoutUrl,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_sync)
            {
                var key = _purchases.Single(pair => pair.Value.PurchaseId == purchaseId).Key;
                var updated = _purchases[key] with
                {
                    Status = PurchaseStatus.CheckoutReady,
                    ProviderReference = providerReference,
                    CheckoutUrl = checkoutUrl
                };
                _purchases[key] = updated;
                return Task.FromResult(updated);
            }
        }
    }

    private sealed class FakePaymentProvider : IPaymentProvider
    {
        private readonly Dictionary<string, ProviderCheckout> _sessions = new(StringComparer.Ordinal);

        public bool FailNextCall { get; set; }
        public int CallCount { get; private set; }
        public ProviderCheckoutRequest? LastRequest { get; private set; }

        public Task<ProviderCheckout> CreateCheckoutAsync(
            ProviderCheckoutRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            LastRequest = request;

            if (FailNextCall)
            {
                FailNextCall = false;
                throw new InvalidOperationException("Simulated provider timeout.");
            }

            if (!_sessions.TryGetValue(request.IdempotencyKey, out var checkout))
            {
                checkout = new ProviderCheckout(
                    $"provider-{_sessions.Count + 1}",
                    new Uri($"https://checkout.example/session-{_sessions.Count + 1}"));
                _sessions.Add(request.IdempotencyKey, checkout);
            }

            return Task.FromResult(checkout);
        }
    }
}
