namespace StudentPortal.API.Models
{
    public class Grade
    {
        public int Id { get; set; }
        public int EnrollmentId { get; set; }
        public Enrollment Enrollment { get; set; } = null!;
        public double Score { get; set; }
        public string LetterGrade { get; set; } = string.Empty;
    }
}