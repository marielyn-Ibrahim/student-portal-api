using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using StudentPortal.API.Data;
using StudentPortal.API.DTOs;
using StudentPortal.API.Models;
using StudentPortal.API.Repositories;
using System.Security.Claims;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseRepository _repo;
        private readonly IMemoryCache _cache;
        private readonly AppDbContext _context;

        public CoursesController(ICourseRepository repo, IMemoryCache cache, AppDbContext context)
        {
            _repo = repo;
            _cache = cache;
            _context = context;
        }

        // Returns all courses for Admin, only teacher's own courses for Teacher
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            if (role == "Teacher")
            {
                var teacherCourses = _context.Courses
                    .Where(c => c.TeacherId == userId)
                    .Select(c => new { c.Id, c.Name, c.Code, c.Credits, c.TeacherId })
                    .ToList();
                return Ok(teacherCourses);
            }

            // Admin or Student — return all
            if (!_cache.TryGetValue("courses", out IEnumerable<Course>? courses))
            {
                courses = await _repo.GetAllAsync();
                _cache.Set("courses", courses, TimeSpan.FromMinutes(5));
            }
            return Ok(courses);
        }

        // Admin can create a course and assign it to any teacher
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(CreateCourseDto dto)
        {
            var course = new Course
            {
                Name = dto.Name,
                Code = dto.Code,
                Credits = dto.Credits,
                TeacherId = dto.TeacherId
            };
            await _repo.AddAsync(course);
            _cache.Remove("courses");
            return Ok("Course created.");
        }

        // Teacher creates their own course (TeacherId taken from token)
        [HttpPost("my-course")]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> CreateMyCourse(CreateMyCourseDto dto)
        {
            var teacherId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var course = new Course
            {
                Name = dto.Name,
                Code = dto.Code,
                Credits = dto.Credits,
                TeacherId = teacherId
            };
            await _repo.AddAsync(course);
            _cache.Remove("courses");
            return Ok("Course created successfully.");
        }
    }
}