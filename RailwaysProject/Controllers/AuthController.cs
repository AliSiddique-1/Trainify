using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;
using RailwaysProject.Models;
using System.Security.Claims;


namespace RailwaysProject.Controllers
{

    public class AuthController : Controller
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context) 
        {
        _context = context;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(User user)
        {
            if (!ModelState.IsValid) 
            {
                ViewBag.Err = "Username is invalid";
                return View();
            }
            if (await _context.Users.AnyAsync(x => x.Email == user.Email))
            {
                ModelState.AddModelError("", "Email already registered.");
                return View(user);
            }
            if (!ModelState.IsValid)
            {
                return View(user);
            }
            var hasher = new PasswordHasher<User>();
            user.Password = hasher.HashPassword(user, user.Password);

            if (user.Role == "Passenger")
            {
                user.IsActive = true;
            }
            else if (user.Role == "Clerk")
            {
                user.IsActive = false;
            }

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Registration Successful. Please Login.";

            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login() 
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string Name, string Password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Name == Name);

            if (user == null)
            {
                ModelState.AddModelError("", "Username doesn't match our records");
                return View();
            }

            var hasher = new PasswordHasher<User>();
            var result = hasher.VerifyHashedPassword(user, user.Password, Password);

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Password incorrect!");
                return View();
            }
            if (user.Role == "Clerk" && !user.IsActive)
            {
                ModelState.AddModelError("", "Your account is waiting for Admin approval.");
                return View();
            }

            user.FailedLogin = 0;
            user.LockEnd = null;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.Name),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()) 
    };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return user.Role switch
            {
                "Admin" => RedirectToAction("Dashboard", "Admin"),
                "Clerk" => RedirectToAction("Dashboard", "Clerk"),
                "Passenger" => RedirectToAction("Index", "Passenger"),
                _ => RedirectToAction("Login", "Auth")
            };
        }
        [HttpGet]
        public IActionResult ExternalLogin(string provider)
        {
            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Auth");

            var properties = new AuthenticationProperties
            {
                RedirectUri = redirectUrl
            };

            return Challenge(properties, provider);
        }
        [HttpGet]
        public async Task<IActionResult> ExternalLoginCallback()
        {
            var result = await HttpContext.AuthenticateAsync();

            if (!result.Succeeded)
                return RedirectToAction("Login");

            var email = result.Principal.FindFirst(ClaimTypes.Email)?.Value;
            var name = result.Principal.FindFirst(ClaimTypes.Name)?.Value;

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                user = new User
                {
                    Name = name ?? email,
                    Email = email,
                    Role = "Passenger"
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.Name),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())
    };

            var identity = new ClaimsIdentity(claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return RedirectToAction("Index", "Passenger");
        }
        [HttpGet]
        public IActionResult ExternalLoginFailure(string? message = null)
        {
            TempData["Error"] = "Google login was cancelled or failed. Please try again.";
            return RedirectToAction("Login");
        }
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Login");
        }
    }
}
