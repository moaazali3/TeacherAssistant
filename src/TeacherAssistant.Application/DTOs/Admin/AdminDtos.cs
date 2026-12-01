namespace TeacherAssistant.Application.DTOs.Admin;

public class AdminTenantItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string TeacherEmail { get; set; } = string.Empty;
    public int StudentsCount { get; set; }
    public int SubjectsCount { get; set; }
}

public class AdminOverviewDto
{
    public int TotalTenants { get; set; }
    public int ActiveTenants { get; set; }
    public int TotalStudents { get; set; }
    public int TotalSubjects { get; set; }
    public int TotalQuizzes { get; set; }
    public IReadOnlyList<AdminTenantItemDto> Tenants { get; set; } = [];
}

public class ToggleTenantStatusDto
{
    public bool IsActive { get; set; }
}
