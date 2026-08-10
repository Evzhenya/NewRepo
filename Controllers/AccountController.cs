using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;

        public AccountController(SignInManager<User> signInManager, UserManager<User> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return Redirect("/");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string Username, string Password, string? returnUrl = null)
        {
            if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Password))
            {
                ViewBag.Error = "Введите логин и пароль";
                return View();
            }

            var result = await _signInManager.PasswordSignInAsync(Username, Password, false, false);
            if (result.Succeeded)
            {
                return LocalRedirect(returnUrl ?? "/");
            }

            ViewBag.Error = "Неверный логин или пароль";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GuestLogin()
        {
            var user = await _userManager.FindByNameAsync("guest");
            if (user == null)
            {
                user = new User
                {
                    UserName = "guest",
                    Email = "guest@example.com",
                    FullName = "Гость",
                    Role = "Guest"
                };
                await _userManager.CreateAsync(user, "guest123");
                await _userManager.AddToRoleAsync(user, "Guest");
            }
            await _signInManager.SignInAsync(user, false);
            return Redirect("/");
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return Redirect("/");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string Username, string Email, string FullName, string Password, string ConfirmPassword)
        {
            if (Password != ConfirmPassword)
            {
                ViewBag.Error = "Пароли не совпадают";
                return View();
            }

            var user = new User
            {
                UserName = Username,
                Email = Email,
                FullName = FullName,
                Role = "Guest"
            };

            var result = await _userManager.CreateAsync(user, Password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, false);
                return Redirect("/");
            }

            ViewBag.Error = string.Join(", ", result.Errors.Select(e => e.Description));
            return View();
        }
    }
}