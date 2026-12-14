namespace Deadliner.API.Models;

public class Zakaz
{
    public int Id { get; set; }

    public string? NomerZakaza { get; set; }

    public string? NomerDogovora { get; set; }

    public string? MontazhSbor { get; set; }

    public int IdKlienta { get; set; }
    public int IdMenedzhera { get; set; }

    public DateOnly DataPriema { get; set; }

    public DateOnly? DataOplaty { get; set; }

    public decimal SummaPredoplaty { get; set; } = 0;

    public DateOnly PlanDataOtgruzki { get; set; }

    public DateOnly? FactDataOtgruzki { get; set; }

    public string Status { get; set; } = "в работе";

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey("IdKlienta")]
    public Klient? Klient { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey("IdMenedzhera")]
    public Sotrudnik? Menedzher { get; set; }

    public ICollection<Izdelie> Izdeliya { get; set; } = new List<Izdelie>();
    public ICollection<EtapZakaza> EtapyZakaza { get; set; } = new List<EtapZakaza>();
    public ICollection<ZhurnalIzmenenii> ZhurnalIzmenenii { get; set; } = new List<ZhurnalIzmenenii>();
}
