using System.Diagnostics;

namespace StudentPortal.API.Models
{
    public class Enrollment
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public User Student { get; set; } = null!;
        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;
        public string Semester { get; set; } = string.Empty;
        public Grade? Grade { get; set; }
    }
}