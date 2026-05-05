using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using StudentPortal.API.Data;
using StudentPortal.API.DTOs;
using StudentPortal.API.Models;

namespace StudentPortal.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GradesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GradesController(AppDbContext context)
        {
            _context = context;
        }

        // Session 7 — LINQ query to get student grades
        [HttpGet("my-grades")]
        public IActionResult GetMyGrades()
        {
            var studentId = int.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var grades = _context.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => new
                {
                    CourseName = e.Course.Name,
                    CourseCode = e.Course.Code,
                    Credits = e.Course.Credits,
                    Score = e.Grade != null ? e.Grade.Score : (double?)null,
                    Letter = e.Grade != null ? e.Grade.LetterGrade : "N/A",
                    Semester = e.Semester
                })
                .ToList();

            return Ok(grades);
        }

        // Session 7 — LINQ aggregation for GPA
        [HttpGet("gpa")]
        public IActionResult GetGpa()
        {
            var studentId = int.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var enrollments = _context.Enrollments
                .Where(e => e.StudentId == studentId && e.Grade != null)
                .Select(e => new { e.Grade!.Score, e.Course.Credits })
                .ToList();

            if (!enrollments.Any())
                return Ok(new { gpa = 0.0 });

            double totalPoints = enrollments
                .Sum(e => ScoreToGradePoints(e.Score) * e.Credits);
            int totalCredits = enrollments.Sum(e => e.Credits);

            return Ok(new { gpa = Math.Round(totalPoints / totalCredits, 2) });
        }

        // Session 7 — LINQ to get all students in a course (for teachers)
        [HttpGet("enrollments/{courseId}")]
        [Authorize(Roles = "Teacher,Admin")]
        public IActionResult GetEnrollments(int courseId)
        {
            var enrollments = _context.Enrollments
                .Where(e => e.CourseId == courseId)
                .Select(e => new
                {
                    EnrollmentId = e.Id,
                    StudentName = e.Student.Name,
                    StudentEmail = e.Student.Email,
                    CurrentGrade = e.Grade != null
                        ? e.Grade.Score : (double?)null,
                    CurrentLetter = e.Grade != null
                        ? e.Grade.LetterGrade : "N/A",
                    Semester = e.Semester
                })
                .ToList();

            return Ok(enrollments);
        }

        // Session 9 — only Teachers/Admins can post grades
        [HttpPost]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> PostGrade(PostGradeDto dto)
        {
            try
            {
                var enrollment = await _context.Enrollments
                    .FindAsync(dto.EnrollmentId);

                if (enrollment == null) return NotFound();

                // Check if grade already exists — update it
                var existing = _context.Grades
                    .FirstOrDefault(g => g.EnrollmentId == dto.EnrollmentId);

                if (existing != null)
                {
                    existing.Score = dto.Score;
                    existing.LetterGrade = ScoreToLetter(dto.Score);
                }
                else
                {
                    var grade = new Grade
                    {
                        EnrollmentId = dto.EnrollmentId,
                        Score = dto.Score,
                        LetterGrade = ScoreToLetter(dto.Score)
                    };
                    _context.Grades.Add(grade);
                }

                await _context.SaveChangesAsync();
                return Ok("Grade posted successfully.");
            }
            catch (Exception ex)
            {
                // Session 6 — error handling
                return StatusCode(500, ex.Message);
            }
        }

        private static string ScoreToLetter(double score) => score switch
        {
            >= 90 => "A",
            >= 80 => "B",
            >= 70 => "C",
            >= 60 => "D",
            _ => "F"
        };

        private static double ScoreToGradePoints(double score) => score switch
        {
            >= 90 => 4.0,
            >= 80 => 3.0,
            >= 70 => 2.0,
            >= 60 => 1.0,
            _ => 0.0
        };
    }
}