using System.ComponentModel.DataAnnotations;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.Stores
{
    public class CreateModel : PageModel
    {
        private readonly StoreService _storeService;

        public CreateModel(StoreService storeService)
        {
            _storeService = storeService;
        }

        [BindProperty]
        public StoreInput Input { get; set; } = new();

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                await _storeService.CreateAsync(
                    Input.Name,
                    Input.Address,
                    Input.Email,
                    Input.Username,
                    Input.Password);

                TempData["StatusMessage"] =
                    "Sklep i jego konto zostały utworzone.";

                return RedirectToPage("./Index");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }

            return Page();
        }

        public class StoreInput
        {
            [Required(ErrorMessage = "Podaj nazwę sklepu.")]
            [StringLength(120)]
            [Display(Name = "Nazwa sklepu")]
            public string Name { get; set; } = string.Empty;

            [StringLength(250)]
            [Display(Name = "Adres")]
            public string? Address { get; set; }

            [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail.")]
            [StringLength(150)]
            [Display(Name = "E-mail")]
            public string? Email { get; set; }

            [Required(ErrorMessage = "Podaj login.")]
            [StringLength(50)]
            [Display(Name = "Login sklepu")]
            public string Username { get; set; } = string.Empty;

            [Required(ErrorMessage = "Podaj hasło.")]
            [MinLength(6, ErrorMessage = "Minimum 6 znaków.")]
            [DataType(DataType.Password)]
            [Display(Name = "Hasło")]
            public string Password { get; set; } = string.Empty;
        }
    }
}