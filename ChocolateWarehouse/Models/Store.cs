using System.ComponentModel.DataAnnotations;

namespace ChocolateWarehouse.Models
{
    public class Store
    {
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Address { get; set; }

        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        public bool IsActive { get; set; } = true;

        public UserAccount? Account { get; set; }

        public ICollection<Order> Orders { get; set; }
            = new List<Order>();

        public ICollection<StoreInventory> Inventories { get; set; }
            = new List<StoreInventory>();
    }
}