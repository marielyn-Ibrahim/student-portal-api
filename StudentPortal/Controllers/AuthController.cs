using Microsoft.AspNetCore.Mvc;
using StudentPortal.API.Data;
using StudentPortal.API.DTOs;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("login")]
        public IActionResult Login(LoginDto dto)
        {
            var user = _context.Users
                .FirstOrDefault(u => u.Email == dto.Email);

            if (user == null)
                return Unauthorized("Invalid email or password.");

            // Try SHA256 first (new accounts)
            var hashedInput = HashPassword(dto.Password);
            if (user.PasswordHash == hashedInput)
                return Ok(new { id = user.Id, name = user.Name, role = user.Role });

            // Try BCrypt as fallback (old database accounts)
            if (BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                // Upgrade hash to SHA256 automatically
                user.PasswordHash = hashedInput;
                _context.SaveChanges();
                return Ok(new { id = user.Id, name = user.Name, role = user.Role });
            }

            return Unauthorized("Invalid email or password.");
        }

        // SHA256 hash — built into .NET, no external package needed
        // public static so Program.cs and AdminController can reuse it
        public static string HashPassword(string password)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }
    }
}