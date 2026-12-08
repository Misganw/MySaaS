namespace Domain.Entities;

public class Position
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Title { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid DepartmentId { get; private set; }

    public Department Department { get; private set; } = null!;

    public ICollection<Employee> Employees { get; private set; } = new HashSet<Employee>();

    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }

    private Position() { }

    public Position(string title, string code, Guid departmentId, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Position title is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Position code is required.");

        if (departmentId == Guid.Empty)
            throw new ArgumentException("Department ID is required.");

        Title = title.Trim();
        Code = code.Trim().ToUpperInvariant();
        DepartmentId = departmentId;
        Description = description?.Trim();
    }

    public void UpdateDetails(string title, string code, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Position title is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Position code is required.");

        Title = title.Trim();
        Code = code.Trim().ToUpperInvariant();
        Description = description?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeDepartment(Guid departmentId)
    {
        if (departmentId == Guid.Empty)
            throw new ArgumentException("Department ID is required.");

        DepartmentId = departmentId;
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
