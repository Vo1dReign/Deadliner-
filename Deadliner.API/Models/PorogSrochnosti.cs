namespace Deadliner.API.Models;

public class PorogSrochnosti
{
    public int Id { get; set; }

    public string Cvet { get; set; } = string.Empty;

    public int DneyOt { get; set; }
    public int DneyDo { get; set; }
}
