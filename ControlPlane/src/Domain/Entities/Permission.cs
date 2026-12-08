namespace Domain.Entities;

public class Permission
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string Module { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public ICollection<RolePermission> RolePermissions { get; private set; } =
        new HashSet<RolePermission>();

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private Permission() { }

    public Permission(string name, string code, string module, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Permission name is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Permission code is required.");

        if (string.IsNullOrWhiteSpace(module))
            throw new ArgumentException("Permission module is required.");

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Module = module.Trim();
        Description = description?.Trim();
    }
}
