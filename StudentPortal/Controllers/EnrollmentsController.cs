using Microsoft.AspNetCore.Mvc;
using StudentPortal.API.Data;
using StudentPortal.API.Models;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EnrollmentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EnrollmentsController(AppDbContext context)
        {
            _context = context;
        }

        // Get all open semesters (for student dropdowns)
        [HttpGet("semesters")]
        public IActionResult GetOpenSemesters()
        {
            var semesters = _context.Semesters
                .Where(s => s.IsOpen)
                .Select(s => new { s.Id, s.Name })
                .ToList();
            return Ok(semesters);
        }

        // Get all courses NOT already enrolled in by this student
        // studentId passed from React (stored after login)
        [HttpGet("available-courses")]
        public IActionResult GetAvailableCourses([FromQuery] int studentId)
        {
            var enrolledCourseIds = _context.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToList();

            var courses = _context.Courses
                .Where(c => !enrolledCourseIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name, c.Code, c.Credits })
                .ToList();

            return Ok(courses);
        }

        // Student enrolls themselves in a course
        // studentId passed from React (stored after login)
        [HttpPost("enroll")]
        public async Task<IActionResult> Enroll(EnrollDto dto)
        {
            try
            {
                // Check semester is open
                var semester = await _context.Semesters.FindAsync(dto.SemesterId);
                if (semester == null || !semester.IsOpen)
                    return BadRequest("This semester is not open for enrollment.");

                // Check not already enrolled
                var already = _context.Enrollments.Any(e =>
                    e.StudentId == dto.StudentId && e.CourseId == dto.CourseId);
                if (already)
                    return BadRequest("You are already enrolled in this course.");

                var enrollment = new Enrollment
                {
                    StudentId = dto.StudentId,
                    CourseId = dto.CourseId,
                    Semester = semester.Name
                };

                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();
                return Ok("Enrolled successfully.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // Admin removes a student from a course
        [HttpDelete("{enrollmentId}")]
        public async Task<IActionResult> Unenroll(int enrollmentId)
        {
            try
            {
                var enrollment = await _context.Enrollments.FindAsync(enrollmentId);
                if (enrollment == null)
                    return NotFound("Enrollment not found.");

                if (_context.Grades.Any(g => g.EnrollmentId == enrollmentId))
                    return BadRequest("Cannot remove — student already has a grade.");

                _context.Enrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
                return Ok("Student removed from course.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }

    // StudentId added to the DTO so it comes from React (no JWT claims needed)
    public record EnrollDto(int StudentId, int CourseId, int SemesterId);
}