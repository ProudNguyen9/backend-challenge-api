namespace BackendChallenge.Api.Models.Dtos.Units;

public class CreateUnitRequest
{
    public string Name { get; set; } = string.Empty;

    public string Symbol { get; set; } = string.Empty;

    public string? Description { get; set; }
}
