using System.ComponentModel.DataAnnotations;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChocolateWarehouse.Pages.Production
{
    public class CreateModel : PageModel
    {
        private readonly ProductService _productService;
        private readonly StockService _stockService;

        public CreateModel(
            ProductService productService,
            StockService stockService)
        {
            _productService = productService;
            _stockService = stockService;
        }

        public List<SelectListItem> ProductOptions { get; set; }
            = new();

        [BindProperty]
        [Range(1, int.MaxValue,
            ErrorMessage = "Wybierz produkt.")]
        public int ProductId { get; set; }

        [BindProperty]
        [Range(1, int.MaxValue,
            ErrorMessage = "Ilość musi być większa od zera.")]
        public int Quantity { get; set; }

        public async Task OnGetAsync()
        {
            await LoadProductsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadProductsAsync();
                return Page();
            }

            try
            {
                await _stockService.ReceiveFromProductionAsync(
                    ProductId,
                    Quantity,
                    GetPerformedBy());

                TempData["StatusMessage"] =
                    $"Przyjęto {Quantity} szt. produktu z produkcji.";

                return RedirectToPage("/Index");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }

            await LoadProductsAsync();

            return Page();
        }

        private async Task LoadProductsAsync()
        {
            var products = await _productService.GetActiveAsync();

            ProductOptions = products.Select(p =>
                new SelectListItem
                {
                    Value = p.Id.ToString(),

                    Text = $"{p.Name} ({p.SKU}) - stan: {p.Quantity} {p.Unit}"
                }).ToList();
        }
        private string GetPerformedBy()
        {
            if (User.IsInRole("Warehouse"))
                return "Pracownik magazynu";

            return User.Identity?.Name ?? "system";
        }
    }
}