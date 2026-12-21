
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WMS_Warehouse_Management_System.Model
{
    public class GoodsDispatchItem
    {
        public int DispatchItemId { get; set; }

        // Foreign Keys
        public int DispatchId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        // Navigation Properties
        [ValidateNever]
        public GoodsDispatch GoodsDispatch { get; set; } = null!;

        [ValidateNever]
        public Product Product { get; set; } = null!;
    }
}
