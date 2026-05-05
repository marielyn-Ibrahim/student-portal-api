using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentPortal.API.Data;
using StudentPortal.API.Models;
using System.Security.Claims;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EnrollmentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EnrollmentsController(AppDbContext context)
        {
            _context = context;
        }

        // Get all open semesters (for student and teacher dropdowns)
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
        [HttpGet("available-courses")]
        [Authorize(Roles = "Student")]
        public IActionResult GetAvailableCourses()
        {
            var studentId = int.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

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
        [HttpPost("enroll")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Enroll(EnrollDto dto)
        {
            try
            {
                var studentId = int.Parse(
                    User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

                // Check semester is open
                var semester = await _context.Semesters.FindAsync(dto.SemesterId);
                if (semester == null || !semester.IsOpen)
                    return BadRequest("This semester is not open for enrollment.");

                // Check not already enrolled
                var already = _context.Enrollments.Any(e =>
                    e.StudentId == studentId && e.CourseId == dto.CourseId);
                if (already)
                    return BadRequest("You are already enrolled in this course.");

                var enrollment = new Enrollment
                {
                    StudentId = studentId,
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
        [Authorize(Roles = "Admin")]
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

    public record EnrollDto(int CourseId, int SemesterId);
}