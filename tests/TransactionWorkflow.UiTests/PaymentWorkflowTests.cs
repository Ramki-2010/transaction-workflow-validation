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

    [TestCase("0.1", "$0.10")]
    [TestCase("1.2", "$1.20")]
    [Category("Formatting")]
    public async Task AmountWithOneDecimal_IsDisplayedWithTwo(string amount, string expectedAmount)
    {
        await _paymentForm.SubmitAsync("INV-1005", amount);

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Does.Contain(expectedAmount));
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

    [TestCase("AB")]
    [TestCase("ABCDEFGHIJKLMNOPQRSTU")]
    [Category("Boundary")]
    public async Task InvoiceReferenceOutsideLengthBounds_IsRejected(string invoice)
    {
        await _paymentForm.SubmitAsync(invoice, "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(),
            Is.EqualTo("Use 3-20 letters, digits, or hyphens for the invoice reference."));
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetInvoiceInvalidStateAsync(), Is.EqualTo("true"));
    }

    [TestCase("ABC")]
    [TestCase("ABCDEFGHIJKLMNOPQRST")]
    [Category("Boundary")]
    public async Task InvoiceReferenceAtLengthBounds_IsAccepted(string invoice)
    {
        await _paymentForm.SubmitAsync(invoice, "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(),
            Does.Contain($"Request validated for {invoice}: $25.00"));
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

    [Test]
    [Category("Recovery")]
    public async Task CorrectingInvalidInvoice_ClearsErrorAndShowsAcceptedState()
    {
        await _paymentForm.SubmitAsync("INV_#7", "25.00");
        Assert.That(await _paymentForm.GetInvoiceInvalidStateAsync(), Is.EqualTo("true"));

        await _paymentForm.SubmitAsync("INV-1006", "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(),
            Does.Contain("Request validated for INV-1006: $25.00"));
        Assert.That(await _paymentForm.GetInvoiceInvalidStateAsync(), Is.EqualTo("false"));
    }

    [Test]
    [Category("Accessibility")]
    public async Task PressingEnter_SubmitsValidRequest()
    {
        await _paymentForm.SubmitWithEnterAsync("INV-1007", "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(),
            Does.Contain("Request validated for INV-1007: $25.00"));
    }
    [TestCase("INV_#7", "25.00", "invoice")]
    [TestCase("INV-2001", "0.00", "amount")]
    [Category("Accessibility")]
    public async Task ValidationError_FocusesInvalidField(string invoice, string amount, string expectedFieldId)
    {
        await _paymentForm.SubmitAsync(invoice, amount);

        Assert.That(await _paymentForm.GetFocusedFieldIdAsync(), Is.EqualTo(expectedFieldId));
    }

    [Test]
    [Category("Validation")]
    public async Task ValidInvoiceWithOuterSpaces_UsesTrimmedReference()
    {
        await _paymentForm.SubmitAsync(" INV-1008 ", "25.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAcceptedStateAsync(),
            Does.Contain("Request validated for INV-1008: $25.00"));
    }

    [Test]
    [Category("Recovery")]
    public async Task InvalidResubmission_ClearsPreviousAcceptedState()
    {
        await _paymentForm.SubmitAsync("INV-1009", "25.00");
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Is.Not.Empty);

        await _paymentForm.SubmitAsync("INV-1009", "0.00");

        Assert.That(await _paymentForm.GetValidationMessageAsync(),
            Is.EqualTo("Amount must be at least 0.01."));
        Assert.That(await _paymentForm.GetAcceptedStateAsync(), Is.Empty);
        Assert.That(await _paymentForm.GetAmountInvalidStateAsync(), Is.EqualTo("true"));
    }

}
