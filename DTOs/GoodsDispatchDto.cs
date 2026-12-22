using System.ComponentModel.DataAnnotations;

namespace WMS_Warehouse_Management_System.DTOs;

public sealed class GoodsDispatchCreateDto
{
    [Required]
    public string DispatchNumber { get; set; } = string.Empty;
    [Required]
    public string RecipientName { get; set; } = string.Empty;
    public string? RecipientAddress { get; set; }
    public List<GoodsDispatchItemCreateDto> Items { get; set; } = [];
}

public sealed class GoodsDispatchItemCreateDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class GoodsDispatchDto
{
    public int DispatchId { get; set; }
    public string DispatchNumber { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string? RecipientAddress { get; set; }
    public string DispatchedByUserId { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime DispatchDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<GoodsDispatchItemDto> Items { get; set; } = [];
}

public sealed class GoodsDispatchItemDto
{
    public int DispatchItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
