using System.ComponentModel.DataAnnotations;

namespace WMS_Warehouse_Management_System.DTOs;

public sealed class GoodsReceiptCreateDto
{
    [Required]
    public string ReceiptNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public List<GoodsReceiptItemCreateDto> Items { get; set; } = [];
}

public sealed class GoodsReceiptItemCreateDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class GoodsReceiptDto
{
    public int ReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string ReceivedByUserId { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime ReceiptDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<GoodsReceiptItemDto> Items { get; set; } = [];
}

public sealed class GoodsReceiptItemDto
{
    public int ReceiptItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
