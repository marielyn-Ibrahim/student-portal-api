using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentPortal.API.Data;
using StudentPortal.API.Models;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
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

        [HttpPost("create-user")]
        public async Task<IActionResult> CreateUser(CreateUserDto dto)
        {
            try
            {
                if (_context.Users.Any(u => u.Email == dto.Email))
                    return BadRequest("Email already exists.");

                var user = new User
                {
                    Name = dto.Name,
                    Email = dto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                    Role = dto.Role
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return Ok($"{dto.Role} account created successfully.");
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
                    user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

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
    }

    public record CreateUserDto(string Name, string Email, string Password, string Role);
    public record UpdateUserDto(int Id, string? Email, string? Password);
    public record CreateSemesterDto(string Name);
}