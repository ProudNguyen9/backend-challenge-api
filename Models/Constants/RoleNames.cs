namespace BackendChallenge.Api.Models.Constants;

public static class RoleNames
{
    public const string Admin = "ADMIN";
    public const string Manager = "MANAGER";
    public const string Staff = "STAFF";
    public const string Accountant = "ACCOUNTANT";

    public static readonly string[] All = [Admin, Manager, Staff, Accountant];
}
