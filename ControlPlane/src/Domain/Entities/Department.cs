namespace Domain.Entities;

public class Department
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    // Optional parent department for organizational hierarchy.
    public Guid? ParentDepartmentId { get; private set; }

    // Navigation properties.
    public Department? ParentDepartment { get; private set; }

    public ICollection<Department> SubDepartments { get; private set; } = new HashSet<Department>();

    public ICollection<Employee> Employees { get; private set; } = new HashSet<Employee>();

    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }
    public ICollection<Position> Positions { get; private set; } = new HashSet<Position>();

    // Required by EF Core.
    private Department() { }

    public Department(
        string name,
        string code,
        string? description = null,
        Guid? parentDepartmentId = null
    )
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Department name is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Department code is required.");

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        ParentDepartmentId = parentDepartmentId;

        CreatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateDetails(string name, string code, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Department name is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Department code is required.");

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeParent(Guid? parentDepartmentId)
    {
        if (parentDepartmentId == Id)
            throw new InvalidOperationException("A department cannot be its own parent.");

        ParentDepartmentId = parentDepartmentId;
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
