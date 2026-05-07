using Microsoft.AspNetCore.Mvc;
using StudentPortal.API.Data;
using StudentPortal.API.Models;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("users")]
        public IActionResult GetUsers()
        {
            var users = _context.Users
                .Select(u => new { u.Id, u.Name, u.Email, u.Role })
                .OrderBy(u => u.Role)
                .ToList();
            return Ok(users);
        }

        // Admin provides Name + Email + Role only
        // System auto-generates the password
        // Password is returned ONCE so Admin can send it privately to the user
        [HttpPost("create-user")]
        public async Task<IActionResult> CreateUser(CreateUserDto dto)
        {
            try
            {
                if (_context.Users.Any(u => u.Email == dto.Email))
                    return BadRequest("Email already exists.");

                // Auto-generate random 8-character password
                string generatedPassword = GeneratePassword();

                var user = new User
                {
                    Name = dto.Name,
                    Email = dto.Email,
                    PasswordHash = AuthController.HashPassword(generatedPassword),
                    Role = dto.Role
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Return the plain password ONCE — Admin copies and sends to the user
                return Ok(new
                {
                    message = $"{dto.Role} account created successfully.",
                    password = generatedPassword
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPut("update-user")]
        public async Task<IActionResult> UpdateUser(UpdateUserDto dto)
        {
            try
            {
                var user = await _context.Users.FindAsync(dto.Id);
                if (user == null)
                    return NotFound("User not found.");

                if (!string.IsNullOrWhiteSpace(dto.Email))
                {
                    if (_context.Users.Any(u => u.Email == dto.Email && u.Id != dto.Id))
                        return BadRequest("Email already in use.");
                    user.Email = dto.Email;
                }

                if (!string.IsNullOrWhiteSpace(dto.Password))
                    user.PasswordHash = AuthController.HashPassword(dto.Password);

                await _context.SaveChangesAsync();
                return Ok("User updated successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // Get all semesters
        [HttpGet("semesters")]
        public IActionResult GetSemesters()
        {
            var semesters = _context.Semesters
                .Select(s => new { s.Id, s.Name, s.IsOpen })
                .ToList();
            return Ok(semesters);
        }

        // Create a new semester
        [HttpPost("semesters")]
        public async Task<IActionResult> CreateSemester(CreateSemesterDto dto)
        {
            if (_context.Semesters.Any(s => s.Name == dto.Name))
                return BadRequest("Semester already exists.");

            var semester = new Semester { Name = dto.Name, IsOpen = true };
            _context.Semesters.Add(semester);
            await _context.SaveChangesAsync();
            return Ok("Semester created.");
        }

        // Open or close a semester
        [HttpPut("semesters/{id}")]
        public async Task<IActionResult> ToggleSemester(int id)
        {
            var semester = await _context.Semesters.FindAsync(id);
            if (semester == null) return NotFound();
            semester.IsOpen = !semester.IsOpen;
            await _context.SaveChangesAsync();
            return Ok($"Semester is now {(semester.IsOpen ? "Open" : "Closed")}.");
        }

        // Random 8-character password generator — loop from Ch1
        private static string GeneratePassword()
        {
            const string chars = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";
            var random = new Random();
            var password = new char[8];
            for (int i = 0; i < password.Length; i++)
                password[i] = chars[random.Next(chars.Length)];
            return new string(password);
        }
    }

    // Password removed — admin no longer types a password, system generates it
    public record CreateUserDto(string Name, string Email, string Role);
    public record UpdateUserDto(int Id, string? Email, string? Password);
    public record CreateSemesterDto(string Name);
}