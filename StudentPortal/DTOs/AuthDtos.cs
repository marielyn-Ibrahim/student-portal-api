namespace StudentPortal.API.DTOs
{
    // Auth
    public record LoginDto(string Email, string Password);

    // Courses
    public record CreateCourseDto(string Name, string Code, int Credits, int TeacherId);
    public record CreateMyCourseDto(string Name, string Code, int Credits);

    // Grades
    public record PostGradeDto(int EnrollmentId, double Score);
}