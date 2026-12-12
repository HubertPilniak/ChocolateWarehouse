using System.ComponentModel.DataAnnotations;

namespace ChocolateWarehouse.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        public string SKU { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        public string Unit { get; set; } = "szt.";

        public bool IsActive { get; set; } = true;

        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();

        public ICollection<StockMovement> StockMovements { get; set; }
            = new List<StockMovement>();

        public ICollection<StoreInventory> StoreInventories { get; set; }
    = new List<StoreInventory>();
    }
}