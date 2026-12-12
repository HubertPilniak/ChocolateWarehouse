using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.Store.Products
{
    public class IndexModel : PageModel
    {
        private readonly StoreInventoryService _inventoryService;

        public IndexModel(StoreInventoryService inventoryService)
        {
            _inventoryService = inventoryService;
        }

        public List<StoreInventory> Products { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public int ProductCount => Products.Count;

        public int PiecesQuantity =>
            GetQuantityByUnit("szt.");

        public int PackagesQuantity =>
            GetQuantityByUnit("opak.");

        public int KilogramsQuantity =>
            GetQuantityByUnit("kg");

        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetStoreId(out int storeId))
                return Forbid();

            Products = await _inventoryService.GetForStoreAsync(storeId);

            return Page();
        }

        public async Task<IActionResult> OnPostUpdateMinimumAsync(
            int productId,
            int minimumQuantity)
        {
            if (!TryGetStoreId(out int storeId))
                return Forbid();

            try
            {
                await _inventoryService.UpdateMinimumQuantityAsync(
                    storeId,
                    productId,
                    minimumQuantity);

                StatusMessage =
                    "Minimalny stan produktu został zaktualizowany.";
            }
            catch (ArgumentException ex)
            {
                ErrorMessage = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                ErrorMessage = ex.Message;
            }

            return RedirectToPage();
        }

        private int GetQuantityByUnit(string unit)
        {
            return Products
                .Where(p => NormalizeUnit(p.Product.Unit) == unit)
                .Sum(p => p.Quantity);
        }

        private static string NormalizeUnit(string? unit)
        {
            return unit?.Trim().ToLowerInvariant() switch
            {
                "szt" or "szt." or "sztuka" or "sztuki" => "szt.",
                "opak" or "opak." or "opakowanie" or "opakowania" => "opak.",
                "kg" or "kilogram" or "kilogramy" => "kg",
                _ => unit?.Trim().ToLowerInvariant() ?? string.Empty
            };
        }

        private bool TryGetStoreId(out int storeId)
        {
            return int.TryParse(
                User.FindFirst("StoreId")?.Value,
                out storeId);
        }
    }
}