using Microsoft.Playwright;

namespace TransactionWorkflow.UiTests.Pages;

/// <summary>Browser actions and accessible locators for the local invoice-request flow.</summary>
public sealed class PaymentFormPage(IPage page)
{
    private ILocator InvoiceReference => page.GetByLabel("Invoice reference");
    private ILocator Amount => page.GetByLabel("Amount (USD)");
    private ILocator SubmitButton => page.GetByRole(AriaRole.Button, new() { Name = "Validate request" });
    private ILocator ValidationMessage => page.GetByRole(AriaRole.Alert);
    private ILocator AcceptedState => page.GetByRole(AriaRole.Status);

    public async Task OpenAsync(string filePath)
    {
        await page.GotoAsync(new Uri(Path.GetFullPath(filePath)).AbsoluteUri);
    }

    public async Task SubmitAsync(string invoiceReference, string amount)
    {
        await InvoiceReference.FillAsync(invoiceReference);
        await Amount.FillAsync(amount);
        await SubmitButton.ClickAsync();
    }

    public async Task SubmitWithEnterAsync(string invoiceReference, string amount)
    {
        await InvoiceReference.FillAsync(invoiceReference);
        await Amount.FillAsync(amount);
        await Amount.PressAsync("Enter");
    }

    public Task<string> GetValidationMessageAsync() => ValidationMessage.InnerTextAsync();
    public Task<string> GetAcceptedStateAsync() => AcceptedState.InnerTextAsync();
    public Task<string?> GetInvoiceInvalidStateAsync() => InvoiceReference.GetAttributeAsync("aria-invalid");
    public Task<string?> GetAmountInvalidStateAsync() => Amount.GetAttributeAsync("aria-invalid");
    public Task<string?> GetFocusedFieldIdAsync() => page.Locator(":focus").GetAttributeAsync("id");
}
