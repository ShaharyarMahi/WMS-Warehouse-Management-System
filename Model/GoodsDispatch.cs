
namespace WMS_Warehouse_Management_System.Model
{
    public class GoodsDispatch
    {
        public int DispatchId { get; set; }

        public string DispatchNumber { get; set; } = string.Empty;

        public string RecipientName { get; set; } = string.Empty;

        public string? RecipientAddress { get; set; }

        // Employee Information
        public string DispatchedByUserId { get; set; } = string.Empty;

        public string? ApprovedByUserId { get; set; }

        public DateTime DispatchDate { get; set; }
            = DateTime.UtcNow;

        public string Status { get; set; } = "Pending";

        public string? RejectionReason { get; set; }

        public DateTime? ApprovedAt { get; set; }

        // Navigation Property
        public ICollection<GoodsDispatchItem> Items { get; set; }
            = new List<GoodsDispatchItem>();
    }
}
