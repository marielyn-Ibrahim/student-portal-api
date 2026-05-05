namespace StudentPortal.API.DTOs
{
    public record RegisterDto(string Name, string Email, string Password);
    public record LoginDto(string Email, string Password);
    public record CreateCourseDto(string Name, string Code, int Credits, int TeacherId);
    public record PostGradeDto(int EnrollmentId, double Score);
}