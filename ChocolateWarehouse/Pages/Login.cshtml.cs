using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ChocolateWarehouse.Pages
{
    public class LoginModel : PageModel
    {
        private readonly AccountService _accountService;

        public LoginModel(AccountService accountService)
        {
            _accountService = accountService;
        }

        [BindProperty]
        public LoginInput Input { get; set; } = new();

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated != true)
                return Page();

            return RedirectToPage("/Index");
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var account = await _accountService.AuthenticateAsync(
                Input.Username,
                Input.Password);

            if (account == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Nieprawidłowy login lub hasło.");

                return Page();
            }

            var claims = new List<Claim>
            {
                new(
                    ClaimTypes.NameIdentifier,
                    account.Id.ToString()),

                new(
                    ClaimTypes.Name,
                    account.Username),

                new(
                    ClaimTypes.Role,
                    account.Role.ToString())
            };

            if (account.StoreId.HasValue)
            {
                claims.Add(new Claim(
                    "StoreId",
                    account.StoreId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false
                });

            return RedirectToPage("/Index");
        }

        private void RedirectLoggedUser()
        {
            if (User.IsInRole("Warehouse"))
                Response.Redirect("/");

            else if (User.IsInRole("Store"))
                Response.Redirect("/Store/Products");
        }

        public class LoginInput
        {
            [Required(ErrorMessage = "Podaj login.")]
            public string Username { get; set; } = string.Empty;

            [Required(ErrorMessage = "Podaj hasło.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }
    }
}