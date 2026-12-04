namespace Deadliner.API.Models;

public class Rol
{
    public int Id { get; set; }

    public string Nazvanie { get; set; } = string.Empty;

    public ICollection<Sotrudnik> Sotrudniki { get; set; } = new List<Sotrudnik>();

    public ICollection<EtapProizvodstva> EtapyProizvodstva { get; set; } = new List<EtapProizvodstva>();
}
