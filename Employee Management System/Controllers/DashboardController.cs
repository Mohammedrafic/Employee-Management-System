using Employee_Management_System.Data;
using Employee_Management_System.DTOs;
using Employee_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<ActionResult<DashboardOverviewResponseDto>> GetOverview(
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var activeEmployeeCount = await dbContext.Employees
            .CountAsync(employee => employee.IsActive, cancellationToken);
        var todaysRecords = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.Date == today)
            .ToListAsync(cancellationToken);
        var pendingLeaveCount = await dbContext.LeaveRequests
            .CountAsync(request => request.Status == "Pending", cancellationToken);
        var onLeaveToday = await dbContext.LeaveRequests
            .CountAsync(
                request => request.Status == "Approved"
                    && request.StartDate <= today
                    && request.EndDate >= today,
                cancellationToken);

        var departmentGroups = await dbContext.Employees
            .AsNoTracking()
            .Where(employee => employee.IsActive)
            .GroupBy(employee => employee.Department)
            .Select(group => new DepartmentSummaryDto
            {
                Name = group.Key,
                EmployeeCount = group.Count()
            })
            .OrderByDescending(group => group.EmployeeCount)
            .ToListAsync(cancellationToken);

        var attendanceTrend = new List<AttendanceDaySummaryDto>();
        for (var dayOffset = 6; dayOffset >= 0; dayOffset--)
        {
            var date = today.AddDays(-dayOffset);
            var dayRecords = await dbContext.AttendanceRecords
                .AsNoTracking()
                .Where(record => record.Date == date)
                .Select(record => record.Status)
                .ToListAsync(cancellationToken);
            var presentCount = dayRecords.Count(status => status is "Present" or "Late");
            attendanceTrend.Add(new AttendanceDaySummaryDto
            {
                Date = date,
                RecordCount = dayRecords.Count,
                PresentCount = presentCount,
                AttendancePercentage = activeEmployeeCount == 0
                    ? 0
                    : Math.Round((decimal)presentCount / activeEmployeeCount * 100, 1)
            });
        }

        var recentEmployees = await dbContext.Employees
            .AsNoTracking()
            .Where(employee => employee.IsActive)
            .OrderByDescending(employee => employee.HireDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        var recentLeaveRequests = await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(request => request.Employee)
            .Where(request => request.Status == "Pending")
            .OrderByDescending(request => request.SubmittedAt)
            .Take(5)
            .ToListAsync(cancellationToken);

        return Ok(new DashboardOverviewResponseDto
        {
            TotalEmployees = activeEmployeeCount,
            PresentToday = todaysRecords.Count(record => record.Status is "Present" or "Late"),
            LateToday = todaysRecords.Count(record => record.Status == "Late"),
            OnLeaveToday = onLeaveToday,
            PendingLeaveRequests = pendingLeaveCount,
            Departments = departmentGroups,
            AttendanceTrend = attendanceTrend,
            RecentlyAddedEmployees = recentEmployees.Select(ToEmployeeResponse).ToList(),
            RecentLeaveRequests = recentLeaveRequests.Select(ToLeaveResponse).ToList()
        });
    }

    private static EmployeeResponseDto ToEmployeeResponse(Employee employee)
    {
        return new EmployeeResponseDto
        {
            Id = employee.Id,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            Department = employee.Department,
            JobTitle = employee.JobTitle,
            Location = employee.Location,
            HireDate = employee.HireDate,
            IsActive = employee.IsActive
        };
    }

    private static LeaveRequestResponseDto ToLeaveResponse(LeaveRequest request)
    {
        return new LeaveRequestResponseDto
        {
            Id = request.Id,
            EmployeeId = request.EmployeeId,
            EmployeeName = $"{request.Employee.FirstName} {request.Employee.LastName}",
            Type = request.Type,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = request.Status,
            SubmittedAt = request.SubmittedAt,
            Notes = request.Notes ?? string.Empty
        };
    }
}
