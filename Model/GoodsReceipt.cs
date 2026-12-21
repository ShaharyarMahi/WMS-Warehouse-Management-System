
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WMS_Warehouse_Management_System.Model
{
    public class GoodsReceipt
    {
        public int ReceiptId { get; set; }

        public string ReceiptNumber { get; set; } = string.Empty;

        // Foreign Key
        public int SupplierId { get; set; }

        // Employee Information
        public string ReceivedByUserId { get; set; } = string.Empty;

        public string? ApprovedByUserId { get; set; }

        public DateTime ReceiptDate { get; set; }
            = DateTime.UtcNow;

        public string Status { get; set; } = "Pending";

        public string? RejectionReason { get; set; }

        public DateTime? ApprovedAt { get; set; }

        // Navigation Properties
        [ValidateNever]
        public Supplier Supplier { get; set; } = null!;

        public ICollection<GoodsReceiptItem> Items { get; set; }
            = new List<GoodsReceiptItem>();
    }
}
