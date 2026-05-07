using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using StudentPortal.API.Data;
using StudentPortal.API.DTOs;
using StudentPortal.API.Models;
using StudentPortal.API.Repositories;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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

        // Returns only the teacher's own courses for Teachers
        // Returns all courses for Admin and Student
        // userId and role passed from React (stored after login)
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int userId, [FromQuery] string role)
        {
            if (role == "Teacher")
            {
                var teacherCourses = _context.Courses
                    .Where(c => c.TeacherId == userId)
                    .Select(c => new { c.Id, c.Name, c.Code, c.Credits, c.TeacherId })
                    .ToList();
                return Ok(teacherCourses);
            }

            // Admin or Student — return all (cached)
            if (!_cache.TryGetValue("courses", out IEnumerable<Course>? courses))
            {
                courses = await _repo.GetAllAsync();
                _cache.Set("courses", courses, TimeSpan.FromMinutes(5));
            }
            return Ok(courses);
        }

        // Admin can create a course and assign it to any teacher
        [HttpPost]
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

        // Teacher creates their own course (teacherId passed from React)
        [HttpPost("my-course")]
        public async Task<IActionResult> CreateMyCourse(CreateMyCourseDto dto, [FromQuery] int teacherId)
        {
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