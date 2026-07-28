namespace BackendChallenge.Api.Models.Constants;

public static class PaymentMethods
{
    public const string Cash = "CASH";
    public const string BankTransfer = "BANK_TRANSFER";
    public const string Card = "CARD";

    public static readonly string[] All = [Cash, BankTransfer, Card];
}
