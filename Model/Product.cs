
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WMS_Warehouse_Management_System.Model
{
    public class Product
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string SKU { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string UnitOfMeasure { get; set; } = string.Empty;

        public int MinimumStockLevel { get; set; }

        // Foreign Key
        public int CategoryId { get; set; }

        // Navigation Property
        [ValidateNever]
        public Category Category { get; set; } = null!;

        public bool IsActive { get; set; } = true;
    }
}
