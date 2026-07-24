namespace BackendChallenge.Api.Models.Constants;

public static class OrderStatuses
{
    public const string Draft = "DRAFT";
    public const string Confirmed = "CONFIRMED";
    public const string Cancelled = "CANCELLED";

    public static readonly string[] All = [Draft, Confirmed, Cancelled];
}
