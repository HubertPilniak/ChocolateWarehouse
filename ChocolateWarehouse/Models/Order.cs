namespace ChocolateWarehouse.Models
{
    public class Order
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store Store { get; set; } = null!;

        public DateTime CreatedAtUtc { get; set; }

        public OrderStatus Status { get; set; }
            = OrderStatus.Placed;

        public ICollection<OrderItem> Items { get; set; }
            = new List<OrderItem>();

        public ICollection<StockMovement> StockMovements { get; set; }
            = new List<StockMovement>();
    }
}