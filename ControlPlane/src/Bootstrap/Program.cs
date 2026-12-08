using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

Console.WriteLine("====================================");
Console.WriteLine("       SaaS Platform Bootstrap");
Console.WriteLine("====================================");
Console.WriteLine();

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ControlDb");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine("ERROR: ControlDB connection string is missing.");
    Console.WriteLine("Set ConnectionStrings__ControlDb first.");
    return;
}

// Configure ControlDB
var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options;

using var dbContext = new AppDbContext(options);

// Check database connection
try
{
    if (!dbContext.Database.CanConnect())
    {
        Console.WriteLine("ERROR: Cannot connect to ControlDB.");
        return;
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Database connection failed: {ex.Message}");
    return;
}

// Only allow initial bootstrap when no platform users exist.
if (dbContext.PlatformUsers.Any())
{
    Console.WriteLine("A platform user already exists.");
    Console.WriteLine("Bootstrap is only allowed before the first platform user is created.");
    return;
}

Console.Write("Full name: ");
var fullName = Console.ReadLine()?.Trim();

Console.Write("Email address: ");
var email = Console.ReadLine()?.Trim();

if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
{
    Console.WriteLine("ERROR: Enter a valid full name and email address.");
    return;
}

Console.Write("Password: ");
var password = ReadPassword();

Console.WriteLine();

if (System.Text.Encoding.UTF8.GetByteCount(password) < 12)
{
    Console.WriteLine("ERROR: Password must be at least 12 bytes.");
    return;
}

if (System.Text.Encoding.UTF8.GetByteCount(password) > 72)
{
    Console.WriteLine("ERROR: BCrypt passwords cannot exceed 72 UTF-8 bytes.");
    return;
}

Console.Write("Confirm password: ");
var confirmPassword = ReadPassword();

Console.WriteLine();

if (password != confirmPassword)
{
    Console.WriteLine("ERROR: Passwords do not match.");
    return;
}

// Hash the password
IPasswordHashingService passwordService = new PasswordHashingService();

var passwordHash = passwordService.HashPassword(password);

// Create the initial SuperAdmin
var platformUser = new PlatformUser(fullName, email, passwordHash, PlatformAdminRole.SuperAdmin);

// The initial SuperAdmin must be active.
platformUser.ChangeStatus(PlatformUserStatus.Active);

// The initial SuperAdmin's email is trusted during bootstrap.
platformUser.VerifyEmail();

dbContext.PlatformUsers.Add(platformUser);

try
{
    dbContext.SaveChanges();

    Console.WriteLine();
    Console.WriteLine("====================================");
    Console.WriteLine("SuperAdmin created successfully!");
    Console.WriteLine($"Name: {platformUser.FullName}");
    Console.WriteLine($"Email: {platformUser.Email}");
    Console.WriteLine($"Role: {platformUser.Role}");
    Console.WriteLine("====================================");
}
catch (DbUpdateException)
{
    Console.WriteLine("ERROR: Could not create the SuperAdmin.");
    Console.WriteLine("Check whether the email address already exists.");
}

static string ReadPassword()
{
    var password = new System.Text.StringBuilder();

    while (true)
    {
        var key = Console.ReadKey(intercept: true);

        if (key.Key == ConsoleKey.Enter)
            break;

        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0)
                password.Length--;

            continue;
        }

        if (!char.IsControl(key.KeyChar))
            password.Append(key.KeyChar);
    }

    return password.ToString();
}
