namespace BackendChallenge.Api.Models.Dtos.Suppliers;

public class SupplierQueryRequest
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 10;
}
