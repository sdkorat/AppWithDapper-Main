using AppWithDapper.Services.User;
using AppWithDapper.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using AppWithDapper.Models;
using AppWithDapper.ViewModel;
using Org.BouncyCastle.Crypto.Generators;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using AppWithDapper.Services.Email;
using Microsoft.Extensions.Caching.Memory;

namespace AppWithDapper.Controllers
{
    public class AuthController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly JwtService _jwtService;
        private readonly IEmailService _emailService;
        private readonly string _secretKey;
        private readonly IMemoryCache _cache;
        private readonly string _cacheKey = "UserList";
        public AuthController(IUserRepository userRepository, JwtService jwtService, IEmailService emailService, IConfiguration configuration,IMemoryCache cache)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
            _emailService = emailService;
            _secretKey = configuration["Jwt:Key"];
            _cache = cache;
        }

        public IActionResult Register()
        {
            string urlReferrer = Request.Headers["Referer"]!.ToString();
            ViewBag.url = urlReferrer;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existingUser = await _userRepository.GetUserByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ViewData["ErrorMessage"] = "Email is already registered.";
                return View(model);
            }

            var passwordHasher = new PasswordHasher<UserAuth>();
            var user = new UserAuth
            {
                Name = model.Name,
                Email = model.Email,
                PasswordHash = passwordHasher.HashPassword(null, model.Password),
                IsDeleted = false
            };

            await _userRepository.RegisterUserAsync(user);
            _cache.Remove(_cacheKey);
            return RedirectToAction("Index", "Home");
        }


        [HttpGet]
        public IActionResult Login()
        {
            string urlReferrer = Request.Headers["Referer"]!.ToString();
            ViewBag.url = urlReferrer;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userRepository.GetUserByUsernameAsync(model.UserName);
            if (user == null)
            {
                ViewData["ErrorMessage"]=  "Invalid username or password.";
                return View(model);
            }

            var passwordHasher = new PasswordHasher<UserAuth>();
            var result = passwordHasher.VerifyHashedPassword(null, user.PasswordHash, model.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                ViewData["ErrorMessage"] = "Invalid username or password.";
                return View(model);
            }

            var token = _jwtService.GenerateToken(user.Name, user.Id);
            var claims = new List<Claim>
              {
                  new Claim(ClaimTypes.Name, user.Name),
                  new Claim(ClaimTypes.Role, user.Role), 
                  new Claim("Id", user.Id.ToString())
              };

            var identity = new ClaimsIdentity(claims, "AuthCookie");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("AuthCookie", principal);

            HttpContext.Response.Cookies.Append("AuthToken", token, new CookieOptions
            {
                HttpOnly = true,
                Expires = DateTime.UtcNow.AddHours(1)
            });
            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Response.Cookies.Delete("AuthToken");

            HttpContext.Session.Clear();
            HttpContext.SignOutAsync("AuthCookie");

            return RedirectToAction("Login", "Auth");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            string urlReferrer = Request.Headers["Referer"]!.ToString();
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userRepository.GetUserByEmailAsync(model.Email);
            if (user == null)
            {
                ViewData["Message"] = "Please,Enter a Registered Email Address.";
                return View();
            }

            var token = _jwtService.GenerateToken(user.Email, user.Id);

            var resetLink = Url.Action("ResetPassword", "Auth", new { token }, Request.Scheme);

            await _emailService.SendEmailAsync(user.Email, "Password Reset Request",
                $"Click the link to reset your password: <a href='{resetLink}'>Reset Password</a>");

            ViewData["Message"] = "Reset Password link sent to the registered Email Address.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
                return BadRequest("Invalid or missing token.");

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_secretKey);

                // Validate the token
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                var email = jwtToken.Claims.Select(x => x.Value).FirstOrDefault();

                // Pass email and token to the view for password reset
                var model = new ResetPasswordViewModel { Email = email, Token = token };
                return View(model);
            }
            catch
            {
                return BadRequest("Invalid or expired token.");
            }
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_secretKey);

                tokenHandler.ValidateToken(model.Token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                var email = jwtToken.Claims.Select(x => x.Value).FirstOrDefault();

                var user = await _userRepository.GetUserByEmailAsync(email);
                if (user == null)
                {
                    ViewData["ErrorMessage"] = "User not found.";
                    return View(model);
                }

                var passwordHasher = new PasswordHasher<UserAuth>();

                var verificationResult = passwordHasher.VerifyHashedPassword(null, user.PasswordHash, model.NewPassword);
                if (verificationResult == PasswordVerificationResult.Success)
                {
                    ViewData["ErrorMessage"] = "New password cannot be the same as the old password.";
                    return View(model);
                }

                // Update the password
                user.PasswordHash = passwordHasher.HashPassword(null, model.NewPassword);
                await _userRepository.UpdateUserAsync(user);

                ViewData["SuccessMessage"] = "Password reset successfully.";
                return View();
            }
            catch
            {
                ViewData["ErrorMessage"] = "Invalid or expired token.";
                return View(model);
            }
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserDetails()
        {
            return View();
        }
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUsers()
        {
            var user = await _userRepository.GetAlluserAsync();
            return Json(new { data = user });
        }
    }
}
