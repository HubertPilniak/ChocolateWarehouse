using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StoreModel = ChocolateWarehouse.Models.Store;

namespace ChocolateWarehouse.Pages.Stores
{
    public class IndexModel : PageModel
    {
        private readonly StoreService _storeService;

        public IndexModel(StoreService storeService)
        {
            _storeService = storeService;
        }

        public List<StoreModel> Stores { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        public async Task OnGetAsync()
        {
            Stores = await _storeService.GetAllAsync();
        }
    }
}