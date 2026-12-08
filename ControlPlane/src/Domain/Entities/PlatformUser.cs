using Domain.Enums;

namespace Domain.Entities;

public class PlatformUser
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string FullName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    // Never store a plain-text password.
    public string PasswordHash { get; private set; } = string.Empty;

    public PlatformAdminRole Role { get; private set; }

    public PlatformUserStatus Status { get; private set; } = PlatformUserStatus.Pending;

    public bool IsEmailVerified { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }

    public DateTime? LastLoginAtUtc { get; private set; }

    private PlatformUser() { }

    public PlatformUser(string fullName, string email, string passwordHash, PlatformAdminRole role)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.");

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role;

        Status = PlatformUserStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.");

        PasswordHash = passwordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeRole(PlatformAdminRole role)
    {
        Role = role;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeStatus(PlatformUserStatus status)
    {
        Status = status;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void VerifyEmail()
    {
        IsEmailVerified = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordSuccessfulLogin()
    {
        if (Status != PlatformUserStatus.Active)
        {
            throw new InvalidOperationException("This platform account is not active.");
        }

        if (!IsEmailVerified)
        {
            throw new InvalidOperationException("Email address has not been verified.");
        }

        LastLoginAtUtc = DateTime.UtcNow;
    }

    public void UpdateProfile(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");

        FullName = fullName.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
