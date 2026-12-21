
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WMS_Warehouse_Management_System.Model
{
    public class GoodsReceiptItem
    {
        public int ReceiptItemId { get; set; }

        // Foreign Keys
        public int ReceiptId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        // Navigation Properties
        [ValidateNever]
        public GoodsReceipt GoodsReceipt { get; set; } = null!;

        [ValidateNever]
        public Product Product { get; set; } = null!;
    }
}

