using Microsoft.AspNetCore.Mvc;
using Adoptly.Web.Models;
using Adoptly.Web.Filters;
using Adoptly.Web.Managers;
using SimpleHashing.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace Adoptly.Web.Controllers;

public class LoginController : Controller
{
    private readonly LoginManager _loginManager;
    private readonly AdopterManager _adopterManager;
    private readonly ShelterManager _shelterManager;
    private readonly AdminManager _adminManager;

    private static readonly ISimpleHash SimpleHash = new SimpleHash();

    // 🔹 Constructor único
    public LoginController(
        LoginManager loginManager,
        AdopterManager adopterManager,
        AdminManager adminManager,
        ShelterManager shelterManager)
    {
        _loginManager = loginManager;
        _shelterManager = shelterManager;
        _adopterManager = adopterManager;
        _adminManager = adminManager;
    }

    [ReturnHomeIfLoggedIn]
    public IActionResult Index() => View(new LoginViewModel());

    [ReturnHomeIfLoggedIn]
    public IActionResult Admin() =>
        View(nameof(Index), new LoginViewModel { Admin = true });

    [HttpPost]
    [ReturnHomeIfLoggedIn]
    public async Task<IActionResult> Submit(LoginViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(nameof(Index), viewModel);

        Login login = Authenticate(viewModel.Email, viewModel.Password);

        if (login is null ||
            (login.User is Adoptly.Web.Models.Admin && !viewModel.Admin) ||
            (viewModel.Admin && login.User is not Adoptly.Web.Models.Admin))
        {
            ModelState.AddModelError("Failure", "Incorrect email or password.");
            return View(nameof(Index), viewModel);
        }


        if (!login.Verified)
        {
            ModelState.AddModelError("Verification", "Please verify your email.");
            return View(nameof(Index), viewModel);
        }

        // 🔐 ROLE
        string role =
            login.User is Admin ? "Admin" :
            login.User is Adopter ? "Adopter" : "Shelter";

        // 🔐 CLAIMS
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, login.User.Username),
            new Claim(ClaimTypes.Email, login.Email),
            new Claim(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        // 🔐 SIGN IN
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal);

        // SESSION
        HttpContext.Session.SetString("Username", login.User.Username);
        HttpContext.Session.SetString("Role", role);

        return RedirectToAction("Index", role);
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    private Login Authenticate(string email, string password)
    {
        Login login = _loginManager.GetByEmail(email);
        return login != null && SimpleHash.Verify(password, login.PasswordHash)
            ? login
            : null;
    }
}
