using Domain.Enums;

namespace Domain.Entities;

public class Employee
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? UserId { get; private set; }

    public string EmployeeNumber { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string MiddleName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? WorkEmail { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime HireDate { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public EmployeeStatus Status { get; private set; } = EmployeeStatus.Active;
    public Guid DepartmentId { get; private set; }
    public Department Department { get; private set; } = null!;
    public Guid PositionId { get; private set; }
    public Position Position { get; private set; } = null!;
    // Optional employee manager.
    public Guid? ManagerId { get; private set; }

    public Employee? Manager { get; private set; }

    public ICollection<Employee> DirectReports { get; private set; } = new HashSet<Employee>();

    // Optional login account.
    public User? User { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }

    private Employee() { }

    public Employee(
        string employeeNumber,
        string firstName,
        string middleName,
        string lastName,
        DateTime hireDate,
        EmploymentType employmentType,
        Guid departmentId,
        Guid positionId,
        string? workEmail = null,
        string? phoneNumber = null,
        Guid? managerId = null
    )
    {
        if (string.IsNullOrWhiteSpace(employeeNumber))
            throw new ArgumentException("Employee number is required.");

        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required.");

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required.");

        if (departmentId == Guid.Empty)
            throw new ArgumentException("Department ID is required.");

        if (positionId == Guid.Empty)
            throw new ArgumentException("Position ID is required.");

        if (managerId == Id)
            throw new ArgumentException("An employee cannot manage themselves.");

        EmployeeNumber = employeeNumber.Trim().ToUpperInvariant();
        FirstName = firstName.Trim();
        MiddleName = middleName.Trim();
        LastName = lastName.Trim();
        WorkEmail = workEmail?.Trim().ToLowerInvariant();
        PhoneNumber = phoneNumber?.Trim();
        HireDate = hireDate;
        EmploymentType = employmentType;
        DepartmentId = departmentId;
        PositionId = positionId;
        ManagerId = managerId;
        Status = EmployeeStatus.Active;
    }

    public void UpdateDetails(
        string firstName,
        string middleName,
        string lastName,
        string? workEmail,
        string? phoneNumber
    )
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required.");

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required.");

        FirstName = firstName.Trim();
        MiddleName = middleName.Trim();
        LastName = lastName.Trim();
        WorkEmail = workEmail?.Trim().ToLowerInvariant();
        PhoneNumber = phoneNumber?.Trim();

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeDepartmentAndPosition(Guid departmentId, Guid positionId)
    {
        if (departmentId == Guid.Empty)
            throw new ArgumentException("Department ID is required.");

        if (positionId == Guid.Empty)
            throw new ArgumentException("Position ID is required.");

        DepartmentId = departmentId;
        PositionId = positionId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void AssignManager(Guid? managerId)
    {
        if (managerId == Id)
            throw new InvalidOperationException("An employee cannot manage themselves.");

        ManagerId = managerId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangeStatus(EmployeeStatus status)
    {
        Status = status;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
