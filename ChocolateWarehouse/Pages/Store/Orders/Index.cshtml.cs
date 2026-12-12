using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.Store.Orders
{
    public class IndexModel : PageModel
    {
        private readonly OrderService _orderService;

        public IndexModel(OrderService orderService)
        {
            _orderService = orderService;
        }

        public List<Order> Orders { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetStoreId(out int storeId))
                return Forbid();

            Orders = await _orderService.GetForStoreAsync(storeId);

            return Page();
        }

        public async Task<IActionResult> OnPostCancelAsync(int orderId)
        {
            if (!TryGetStoreId(out int storeId))
                return Forbid();

            try
            {
                await _orderService.CancelOrderForStoreAsync(
                    orderId,
                    storeId,
                    User.Identity?.Name ?? "Sklep");

                StatusMessage =
                    $"Zamówienie #{orderId} zostało anulowane.";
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

        private bool TryGetStoreId(out int storeId)
        {
            return int.TryParse(
                User.FindFirst("StoreId")?.Value,
                out storeId);
        }
    }
}