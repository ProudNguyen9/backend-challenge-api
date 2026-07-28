namespace BackendChallenge.Api.Models.Constants;

public static class PaymentStatuses
{
    public const string Unpaid = "UNPAID";
    public const string Partial = "PARTIAL";
    public const string Paid = "PAID";

    public static readonly string[] All = [Unpaid, Partial, Paid];
}
