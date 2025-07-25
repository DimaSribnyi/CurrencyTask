namespace CurrencyServices.Options;

public class CurrencyOptions
{
    public required string BaseCurrency { get; set; }
    public required List<string> RestrictedCurrencies { get; set; }
}