namespace CurrencyServices.Options;

public class ThirdPartyApiOptions
{
    public required string FrankfurterApiLink { get; set; }
    public int RetryAttempts { get; set; }
}