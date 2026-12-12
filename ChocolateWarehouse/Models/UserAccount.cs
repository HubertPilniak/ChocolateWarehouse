using System.ComponentModel.DataAnnotations;

namespace ChocolateWarehouse.Models
{
    public class UserAccount
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public AccountRole Role { get; set; }

        public bool IsActive { get; set; } = true;

        public int? StoreId { get; set; }

        public Store? Store { get; set; }
    }
}