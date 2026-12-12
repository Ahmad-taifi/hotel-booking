using System.Security.Claims;
using Hotel.Core.Entities;
using Hotel.Data;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace Hotel.Web.Controllers;

public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var fullName = model.FullName.Trim();
        var phone = (model.Phone ?? "").Trim();

        using var db = new HotelDbContext();
        if (db.Clients.Any(c => c.Email.ToLower() == email.ToLower()))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var client = new Client
        {
            FullName = fullName,
            Email = email,
            Phone = phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password)
        };

        db.Clients.Add(client);
        db.SaveChanges();

        Log.Information("Registered web client {ClientId} ({Email})", client.Id, client.Email);

        await SignInClientAsync(client);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();

        using var db = new HotelDbContext();
        var client = db.Clients.FirstOrDefault(c => c.Email.ToLower() == email.ToLower());

        if (client == null ||
            string.IsNullOrEmpty(client.PasswordHash) ||
            !BCrypt.Net.BCrypt.Verify(model.Password, client.PasswordHash))
        {
            Log.Warning("Failed web login attempt for {Email}", email);
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        await SignInClientAsync(client);
        Log.Information("Client {ClientId} ({Email}) signed in", client.Id, client.Email);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Log.Information("Client {Email} signed out", email);
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInClientAsync(Client client)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, client.Id.ToString()),
            new(ClaimTypes.Name, client.FullName),
            new(ClaimTypes.Email, client.Email)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}
