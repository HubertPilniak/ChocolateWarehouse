using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages.StockHistory
{
    public class IndexModel : PageModel
    {
        private readonly StockService _stockService;

        public IndexModel(StockService stockService)
        {
            _stockService = stockService;
        }

        public List<StockMovement> Movements { get; set; } = new();

        public async Task OnGetAsync()
        {
            Movements = await _stockService.GetHistoryAsync();
        }

        public static string MovementLabel(StockMovementType type)
        {
            return type switch
            {
                StockMovementType.ProductionReceipt =>
                    "Przyjęcie z produkcji",

                StockMovementType.OrderPlacement =>
                    "Zamówienie",

                StockMovementType.OrderCancellation =>
                    "Anulowanie zamówienia",

                StockMovementType.ManualAdjustment =>
                    "Korekta magazynowa",

                _ => "Nieznana operacja"
            };
        }
    }
}