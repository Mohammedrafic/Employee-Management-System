using Employee_Management_System.Data;
using Employee_Management_System.DTOs;
using Employee_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Controllers;

[ApiController]
[Authorize]
[Route("api/leave-requests")]
public class LeaveRequestsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestResponseDto>>> GetAll(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var query = dbContext.LeaveRequests
            .AsNoTracking()
            .Include(request => request.Employee)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(request => request.Status == status);
        }

        var requests = await query
            .OrderByDescending(request => request.SubmittedAt)
            .Select(request => new LeaveRequestResponseDto
            {
                Id = request.Id,
                EmployeeId = request.EmployeeId,
                EmployeeName = request.Employee.FirstName + " " + request.Employee.LastName,
                Type = request.Type,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Status = request.Status,
                SubmittedAt = request.SubmittedAt,
                Notes = request.Notes ?? string.Empty
            })
            .ToListAsync(cancellationToken);

        return Ok(requests);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var request = await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return request is null ? NotFound() : Ok(ToResponse(request));
    }

    [HttpPost]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> Create(
        LeaveRequestCreateDto request,
        CancellationToken cancellationToken)
    {
        if (request.StartDate == default
            || request.EndDate == default
            || request.EndDate < request.StartDate)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Leave dates are invalid.",
                Detail = "The end date must be on or after the start date.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(item => item.Id == request.EmployeeId && item.IsActive, cancellationToken);
        if (employee is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Active employee not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = employee.Id,
            Employee = employee,
            Type = request.Type.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = "Pending",
            SubmittedAt = DateTime.UtcNow,
            Notes = request.Notes?.Trim()
        };

        dbContext.LeaveRequests.Add(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = leaveRequest.Id }, ToResponse(leaveRequest));
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> SetStatus(
        int id,
        LeaveRequestStatusDto request,
        CancellationToken cancellationToken)
    {
        var leaveRequest = await dbContext.LeaveRequests
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (leaveRequest is null)
        {
            return NotFound();
        }

        if (leaveRequest.Status != "Pending")
        {
            return Conflict(new ProblemDetails
            {
                Title = "Only pending leave requests can be reviewed.",
                Status = StatusCodes.Status409Conflict
            });
        }

        leaveRequest.Status = request.Status;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(leaveRequest));
    }

    private static LeaveRequestResponseDto ToResponse(LeaveRequest request)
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
