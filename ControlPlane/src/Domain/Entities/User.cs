using Domain.Enums;

namespace Domain.Entities;

public class User
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Email { get; private set; } = string.Empty;

    // Store a password hash, never a plain-text password.
    public string PasswordHash { get; private set; } = string.Empty;
    public UserStatus Status { get; private set; } = UserStatus.Pending;
    public bool IsEmailVerified { get; private set; }
    public string? OtpHash { get; private set; }

    public DateTime? OtpExpiredAt { get; private set; }

    public int OtpAttempts { get; private set; }

    public OtpPurpose? OtpPurpose { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }

    // Optional employee association.
    // public Guid? EmployeeId { get; private set; }
    // public Employee? Employee { get; private set; }
    public ICollection<UserRole> UserRoles { get; private set; } = new HashSet<UserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } =
        new HashSet<RefreshToken>();
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    private User() { }

    public User(string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.");
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        // EmployeeId = employeeId;
        Status = UserStatus.Pending;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.");

        PasswordHash = passwordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void VerifyEmail()
    {
        IsEmailVerified = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeStatus(UserStatus status)
    {
        Status = status;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordSuccessfulLogin()
    {
        if (Status != UserStatus.Active)
            throw new InvalidOperationException("Only active users can log in.");

        if (!IsEmailVerified)
            throw new InvalidOperationException("Email address has not been verified.");

        LastLoginAtUtc = DateTime.UtcNow;
    }

    // public void LinkEmployee(Guid employeeId)
    // {
    //     if (employeeId == Guid.Empty)
    //         throw new ArgumentException("Employee ID is required.");

    //     EmployeeId = employeeId;
    //     UpdatedAtUtc = DateTime.UtcNow;
    // }
}
