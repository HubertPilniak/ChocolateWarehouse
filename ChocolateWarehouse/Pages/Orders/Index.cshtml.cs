using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.Orders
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

        public async Task OnGetAsync()
        {
            Orders = await _orderService.GetAllAsync();
        }

        public async Task<IActionResult> OnPostCancelAsync(int orderId)
        {
            try
            {
                await _orderService.CancelOrderAsync(
                    orderId,
                    GetPerformedBy());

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

        private string GetPerformedBy()
        {
            if (User.IsInRole("Warehouse"))
                return "Pracownik magazynu";

            return User.Identity?.Name ?? "system";
        }
    }
}