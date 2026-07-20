namespace BackendChallenge.Api.Models.Dtos.Customers;

public class CustomerQueryRequest
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 10;
}
