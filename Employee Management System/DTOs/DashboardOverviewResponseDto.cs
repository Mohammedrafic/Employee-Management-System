namespace Employee_Management_System.DTOs;

public class DashboardOverviewResponseDto
{
    public int TotalEmployees { get; set; }

    public int PresentToday { get; set; }

    public int LateToday { get; set; }

    public int OnLeaveToday { get; set; }

    public int PendingLeaveRequests { get; set; }

    public IReadOnlyList<DepartmentSummaryDto> Departments { get; set; } = [];

    public IReadOnlyList<AttendanceDaySummaryDto> AttendanceTrend { get; set; } = [];

    public IReadOnlyList<EmployeeResponseDto> RecentlyAddedEmployees { get; set; } = [];

    public IReadOnlyList<LeaveRequestResponseDto> RecentLeaveRequests { get; set; } = [];
}

public class DepartmentSummaryDto
{
    public string Name { get; set; } = string.Empty;

    public int EmployeeCount { get; set; }
}

public class AttendanceDaySummaryDto
{
    public DateOnly Date { get; set; }

    public int RecordCount { get; set; }

    public int PresentCount { get; set; }

    public decimal AttendancePercentage { get; set; }
}
