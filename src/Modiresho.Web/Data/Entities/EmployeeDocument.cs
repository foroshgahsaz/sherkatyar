namespace Modiresho.Web.Data.Entities;

public enum DocumentAccessLevel
{
    SelfOnly = 0,
    HrAndManagement = 1,
    ManagementOnly = 2,
    AllStaff = 3,
}

public sealed class EmployeeDocument
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public required string Title { get; set; }

    public int StoredFileId { get; set; }

    public StoredFile? File { get; set; }

    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.HrAndManagement;
}