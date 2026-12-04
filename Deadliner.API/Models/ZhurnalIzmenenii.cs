namespace Deadliner.API.Models;

public class ZhurnalIzmenenii
{
    public int Id { get; set; }

    public int IdZakaza { get; set; }

    public int IdSotrudnika { get; set; }

    public DateTime DataIzmenenia { get; set; } = DateTime.UtcNow;

    public string? OpisanieIzmenenia { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey("IdZakaza")]
    public Zakaz? Zakaz { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.ForeignKey("IdSotrudnika")]
    public Sotrudnik? Sotrudnik { get; set; }
}
