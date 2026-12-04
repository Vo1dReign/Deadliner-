namespace Deadliner.API.Models;

public class Klient
{
    public int Id { get; set; }

    public string FioNazvanie { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    public string? AdresObekta { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Zakaz> Zakazy { get; set; } = new List<Zakaz>();
}
