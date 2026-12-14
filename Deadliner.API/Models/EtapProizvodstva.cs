namespace Deadliner.API.Models;

public class EtapProizvodstva
{
    public int Id { get; set; }

    public string Nazvanie { get; set; } = string.Empty;

    public int PoryadkovyNomer { get; set; }

    public string TipEtapa { get; set; } = "базовый";

    public int? IdRoliOtvetstvennogo { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(IdRoliOtvetstvennogo))]
    public Rol? RolOtvetstvennogo { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<EtapZakaza> EtapyZakazov { get; set; } = new List<EtapZakaza>();
}
