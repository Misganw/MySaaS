using Domain.Enums;

namespace Application.DTOs.Organization;

public class UpdateOrganizationStatusRequest
{
    public OrganizationStatus Status { get; set; }
}