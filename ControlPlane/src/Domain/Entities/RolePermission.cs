namespace Domain.Entities;

public class RolePermission
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = null!;

    public Guid PermissionId { get; private set; }

    public Permission Permission { get; private set; } = null!;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private RolePermission() { }

    public RolePermission(Guid roleId, Guid permissionId)
    {
        if (roleId == Guid.Empty)
            throw new ArgumentException("Role ID is required.");

        if (permissionId == Guid.Empty)
            throw new ArgumentException("Permission ID is required.");

        RoleId = roleId;
        PermissionId = permissionId;
    }
}
