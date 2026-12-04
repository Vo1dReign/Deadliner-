namespace Deadliner.API.Models;

public class Sotrudnik
{
    public int Id { get; set; }

    public string Fio { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    public int IdRoli { get; set; }

    public string Login { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public string Parol { get; set; } = string.Empty;

    public string? Foto { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey("IdRoli")]
    public Rol? Rol { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Zakaz> Zakazy { get; set; } = new List<Zakaz>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<EtapZakaza> EtapyZakazov { get; set; } = new List<EtapZakaza>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<ZhurnalIzmenenii> ZhurnalIzmenenii { get; set; } = new List<ZhurnalIzmenenii>();
}
