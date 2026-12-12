using System.ComponentModel.DataAnnotations;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.Products
{
    public class CreateModel : PageModel
    {
        private readonly ProductService _productService;

        public CreateModel(ProductService productService)
        {
            _productService = productService;
        }

        [BindProperty]
        public ProductInput Input { get; set; } = new();

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                await _productService.CreateAsync(
                    Input.Name,
                    Input.SKU,
                    Input.Unit,
                    Input.Description);

                TempData["StatusMessage"] =
                    "Produkt został poprawnie dodany.";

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

        public class ProductInput
        {
            [Required(ErrorMessage = "Podaj nazwę produktu.")]
            [StringLength(120)]
            [Display(Name = "Nazwa produktu")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Podaj kod SKU.")]
            [StringLength(40)]
            [Display(Name = "Kod SKU")]
            public string SKU { get; set; } = string.Empty;

            [Required]
            [StringLength(20)]
            [Display(Name = "Jednostka")]
            public string Unit { get; set; } = "szt.";

            [StringLength(500)]
            [Display(Name = "Opis")]
            public string? Description { get; set; }
        }
    }
}