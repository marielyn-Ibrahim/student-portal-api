using Microsoft.EntityFrameworkCore;
using StudentPortal.API.Controllers;
using StudentPortal.API.Data;
using StudentPortal.API.Middleware;
using StudentPortal.API.Models;
using StudentPortal.API.Repositories;

var builder = WebApplication.CreateBuilder(args);

// EF Core + SQLite — covered in Ch8
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration
        .GetConnectionString("DefaultConnection")));

// Repository pattern — covered in Ch8
builder.Services.AddScoped<ICourseRepository, CourseRepository>();

// IMemoryCache — covered in Ch8
builder.Services.AddMemoryCache();

builder.Services.AddControllers();

// CORS — needed to allow React (port 3000) to call ASP.NET (port 5238)
builder.Services.AddCors(options =>
    options.AddPolicy("AllowReact",
        p => p.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

// Global error handler middleware — covered in Ch8
app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseCors("AllowReact");
app.MapControllers();

app.Logger.LogInformation("Student Portal API started.");

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();

    // Only seed the admin account if no users exist yet
    if (!context.Users.Any())
    {
        var admin = new User
        {
            Name = "Admin",
            Email = "admin@university.edu",
            PasswordHash = AuthController.HashPassword("admin123"),
            Role = "Admin"
        };

        context.Users.Add(admin);
        context.SaveChanges();

        app.Logger.LogInformation("Admin account created.");
    }
}

app.Run();