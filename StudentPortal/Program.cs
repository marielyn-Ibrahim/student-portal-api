using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StudentPortal.API.Data;
using StudentPortal.API.Middleware;
using StudentPortal.API.Models;
using StudentPortal.API.Repositories;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration
        .GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddMemoryCache();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
    options.AddPolicy("AllowReact",
        p => p.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("AllowReact");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Logger.LogInformation("Student Portal API started.");

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();

    if (!context.Users.Any())
    {
        var admin = new User
        {
            Name = "Admin User",
            Email = "admin@university.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
            Role = "Admin"
        };

        var teacher1 = new User
        {
            Name = "Dr. Rony Ibrahim",
            Email = "rony@university.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("teacher123"),
            Role = "Teacher"
        };

        var teacher2 = new User
        {
            Name = "Dr. Sarah Hassan",
            Email = "sarah@university.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("teacher123"),
            Role = "Teacher"
        };

        var student = new User
        {
            Name = "Maria Student",
            Email = "maria@university.edu",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("student123"),
            Role = "Student"
        };

        context.Users.AddRange(admin, teacher1, teacher2, student);
        context.SaveChanges();

        // Seed a default open semester
        var semester = new Semester { Name = "Spring 2026", IsOpen = true };
        context.Semesters.Add(semester);
        context.SaveChanges();

        var courses = new List<Course>
        {
            new() { Name = "New Generation Programming",
                Code = "I3332", Credits = 3, TeacherId = teacher1.Id },
            new() { Name = "Database Systems",
                Code = "I2210", Credits = 3, TeacherId = teacher1.Id },
            new() { Name = "Web Development",
                Code = "I3310", Credits = 3, TeacherId = teacher2.Id },
            new() { Name = "Software Engineering",
                Code = "I3401", Credits = 3, TeacherId = teacher2.Id },
            new() { Name = "Computer Networks",
                Code = "I3220", Credits = 3, TeacherId = teacher1.Id },
        };

        context.Courses.AddRange(courses);
        context.SaveChanges();

        app.Logger.LogInformation("Test data seeded successfully.");
    }
}

app.Run();