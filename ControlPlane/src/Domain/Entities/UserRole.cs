namespace Domain.Entities;

public class UserRole
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = null!;

    public DateTime AssignedAtUtc { get; private set; } = DateTime.UtcNow;

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.");

        if (roleId == Guid.Empty)
            throw new ArgumentException("Role ID is required.");

        UserId = userId;
        RoleId = roleId;
    }
}
