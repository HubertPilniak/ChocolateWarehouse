namespace ChocolateWarehouse.Models
{
    public class StockMovement
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public int? OrderId { get; set; }

        public Order? Order { get; set; }

        public int QuantityChange { get; set; }

        public StockMovementType MovementType { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public string PerformedBy { get; set; } = "system";
    }
}