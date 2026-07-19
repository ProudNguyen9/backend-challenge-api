namespace BackendChallenge.Api.Models.Dtos.Products;

public class ProductQueryRequest
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 10;
}
