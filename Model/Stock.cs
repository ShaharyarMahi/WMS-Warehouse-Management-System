
namespace WMS_Warehouse_Management_System.Model
{
    public class Stock
    {
        public int StockId { get; set; }

        // Foreign Key
        public int ProductId { get; set; }

        public int Quantity { get; set; } = 0;

        public DateTime LastUpdated { get; set; }
            = DateTime.UtcNow;

        // Navigation Property
        public Product Product { get; set; } = null!;
    }
}
