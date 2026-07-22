namespace BackendChallenge.Api.Models.Constants;

public static class StockTransactionTypes
{
    public const string Import = "IMPORT";
    public const string Export = "EXPORT";
    public const string Adjustment = "ADJUSTMENT";

    public static readonly string[] All = [Import, Export, Adjustment];
}
