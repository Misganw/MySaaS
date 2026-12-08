namespace Domain.Entities;

public class Role
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public bool IsSystemRole { get; private set; }

    public bool IsActive { get; private set; } = true;

    public ICollection<UserRole> UserRoles { get; private set; } = new HashSet<UserRole>();

    public ICollection<RolePermission> RolePermissions { get; private set; } =
        new HashSet<RolePermission>();

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }

    private Role() { }

    public Role(string name, string code, string? description = null, bool isSystemRole = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Role name is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Role code is required.");

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        IsSystemRole = isSystemRole;
    }

    public void UpdateDetails(string name, string code, string? description)
    {
        if (IsSystemRole)
            throw new InvalidOperationException(
                "System roles cannot be modified through this operation."
            );

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Role name is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Role code is required.");

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
