namespace CurrencyServices.Models;

public class HistoricalRate
{
    public DateTime Date { get; set; }

    // Ключ — валюта, значение — курс
    public Dictionary<string, decimal> Rates { get; set; } = new();
}