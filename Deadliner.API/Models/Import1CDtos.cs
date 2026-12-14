namespace Deadliner.API.Models;

public class Import1CPreviewItemDto
{
    public int RowIndex { get; set; }
    public string DocNumber { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public bool IsExistingClient { get; set; }
    public int? ExistingClientId { get; set; }
    public DateOnly? PaymentDate { get; set; }
    public DateOnly OrderDate { get; set; }
    public DateOnly PlanShipDate { get; set; }
    public DateOnly? FactShipDate { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Currency { get; set; } = "BYN";
    public string? Author { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Comment { get; set; }
    public string? Contract { get; set; }
    public string? ProductName { get; set; }
    public string? QuantityOrMount { get; set; }
    public bool HasExplicitShipDate { get; set; }
    public List<string> RequiredStages { get; set; } = new();
    public Dictionary<string, string> StageStatuses { get; set; } = new();
    public string? SheetName { get; set; }
    public bool Selected { get; set; } = true;
}

public class Import1CConfirmRequest
{
    public List<Import1CPreviewItemDto> Items { get; set; } = new();
    public int? DefaultManagerId { get; set; }
}

public class Import1CResultDto
{
    public bool Success { get; set; }
    public int TotalImported { get; set; }
    public int NewClientsCreated { get; set; }
    public List<int> CreatedOrderIds { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}
