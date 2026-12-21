
namespace WMS_Warehouse_Management_System.Model
{
    public class StockMovement
    {
        public int StockMovementId { get; set; }

        // Foreign Key
        public int ProductId { get; set; }

        // Employee who performed the operation
        public string UserId { get; set; } = string.Empty;

        // IN, OUT, ADJUSTMENT
        public string MovementType { get; set; } = string.Empty;

        public int Quantity { get; set; }

        // GOODS_RECEIPT, GOODS_DISPATCH, ADJUSTMENT
        public string ReferenceType { get; set; } = string.Empty;

        public int ReferenceId { get; set; }

        public DateTime MovementDate { get; set; }
            = DateTime.UtcNow;

        public string? Remarks { get; set; }

        // Navigation Property
        public Product Product { get; set; } = null!;
    }
}
