using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using TransactionWorkflow.UiTests.Pages;

namespace TransactionWorkflow.UiTests;

[TestFixture]
public sealed class PaymentWorkflowTests : PageTest
{
    private PaymentFormPage _paymentForm = null!;

    [SetUp]
    public async Task OpenDemoAsync()
    {
        _paymentForm = new PaymentFormPage(Page);
        var demoPath = Path.Combine(AppContext.BaseDirectory, "demo", "index.html");
        await _paymentForm.OpenAsync(demoPath);
    }

    [Test]
    [Category("Smoke")]
    public async Task ValidInvoiceAndAmount_ShowsValidatedRequest()
    {
        await _paymentForm.SubmitAsync("INV-1001", "125.50");

        var acceptedState = await _paymentForm.GetAcceptedStateAsync();
        Assert.That(acceptedState, Does.Contain("Request validated for INV-1001"));
        Assert.That(acceptedState, Does.Contain("$125.50"));
        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetInvoiceInvalidStateAsync(), Is.EqualTo("false"));
        Assert.That(await _paymentForm.GetAmountInvalidStateAsync(), Is.EqualTo("false"));
    }

    [TestCase("", "Enter a valid amount.")]
    [TestCase("0.00", "Amount must be at least 0.01.")]
    [TestCase("-1.00", "Amount must be at least 0.01.")]
    [TestCase("0.001", "Amount must be at least 0.01.")]
    [TestCase("1.001", "Enter a valid amount with no more than two decimal places.")]
    [TestCase("100000.01", "Amount must not exceed 100,000.00.")]
    [Category("Validation")]
    public async Task InvalidAmount_ShowsErrorWithoutAcceptedState(string amount, string expectedMessage)
    {
        await _paymentForm.SubmitAsync("INV-1002", amount);

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.EqualTo(expectedMessage));
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAmountInvalidStateAsync(), Is.EqualTo("true"));
    }

    [TestCase("0.01")]
    [TestCase("100000.00")]
    [Category("Boundary")]
    public async Task AmountAtSupportedBoundary_IsAccepted(string amount)
    {
        await _paymentForm.SubmitAsync("INV-1004", amount);

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Does.Contain($"Request validated for INV-1004: ${amount}"));
    }

    [TestCase("", "Enter an invoice reference.")]
    [TestCase("   ", "Enter an invoice reference.")]
    [TestCase("INV_#7", "Use 3-20 letters, digits, or hyphens for the invoice reference.")]
    [Category("Validation")]
    public async Task InvalidInvoiceReference_ShowsErrorWithoutAcceptedState(string invoice, string expectedMessage)
    {
        await _paymentForm.SubmitAsync(invoice, "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.EqualTo(expectedMessage));
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetInvoiceInvalidStateAsync(), Is.EqualTo("true"));
    }

    [Test]
    [Category("Recovery")]
    public async Task CorrectingInvalidAmount_ClearsErrorAndShowsAcceptedState()
    {
        await _paymentForm.SubmitAsync("INV-1003", "0.00");
        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Not.Empty);
        Assert.That(await _paymentForm.GetAmountInvalidStateAsync(), Is.EqualTo("true"));

        await _paymentForm.SubmitAsync("INV-1003", "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Does.Contain("Request validated for INV-1003"));
        Assert.That(await _paymentForm.GetAmountInvalidStateAsync(), Is.EqualTo("false"));
    }
}


