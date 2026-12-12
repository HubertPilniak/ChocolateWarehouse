using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ChocolateWarehouse.Pages.Store.Orders
{
    public class CreateModel : PageModel
    {
        private readonly OrderService _orderService;
        private readonly ProductService _productService;

        public CreateModel(
            OrderService orderService,
            ProductService productService)
        {
            _orderService = orderService;
            _productService = productService;
        }

        [BindProperty]
        public List<OrderLineInput> Items { get; set; }
            = CreateEmptyItems();

        public List<SelectListItem> ProductOptions { get; set; }
            = new();

        public async Task OnGetAsync()
        {
            await LoadProductsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadProductsAsync();

            string? storeIdValue = User.FindFirst("StoreId")?.Value;

            if (!int.TryParse(storeIdValue, out int storeId))
                return Forbid();

            var requestedItems = new List<OrderLineRequest>();

            foreach (var item in Items)
            {
                if (item.ProductId == 0 && item.Quantity == 0)
                    continue;

                if (item.ProductId <= 0 || item.Quantity <= 0)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Każda wypełniona pozycja musi posiadać " +
                        "produkt i ilość większą od zera.");

                    continue;
                }

                requestedItems.Add(new OrderLineRequest(
                    item.ProductId,
                    item.Quantity));
            }

            if (!requestedItems.Any())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Zamówienie musi zawierać przynajmniej jeden produkt.");
            }

            if (!ModelState.IsValid)
                return Page();

            try
            {
                int orderId = await _orderService.PlaceOrderAsync(
                    storeId,
                    requestedItems,
                    User.Identity?.Name ?? "Sklep");

                TempData["StatusMessage"] =
                    $"Zamówienie #{orderId} zostało złożone.";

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

        private async Task LoadProductsAsync()
        {
            var products = await _productService.GetActiveAsync();

            ProductOptions = products.Select(p =>
                new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Name} ({p.SKU})"
                }).ToList();
        }

        private static List<OrderLineInput> CreateEmptyItems()
        {
            return Enumerable.Range(0, 5)
                .Select(_ => new OrderLineInput())
                .ToList();
        }

        public class OrderLineInput
        {
            public int ProductId { get; set; }

            public int Quantity { get; set; }
        }
    }
}