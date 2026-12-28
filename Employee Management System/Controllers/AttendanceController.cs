using Employee_Management_System.Data;
using Employee_Management_System.DTOs;
using Employee_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Controllers;

[ApiController]
[Authorize]
[Route("api/attendance")]
public class AttendanceController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<AttendanceSummaryResponseDto>> GetSummary(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var attendanceDate = date ?? DateOnly.FromDateTime(DateTime.Now);
        var records = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.Date == attendanceDate)
            .ToListAsync(cancellationToken);
        var completedWorkedMinutes = records
            .Where(record => record.CheckIn.HasValue && record.CheckOut.HasValue)
            .Select(GetWorkedMinutes)
            .ToList();

        return Ok(new AttendanceSummaryResponseDto
        {
            Date = attendanceDate,
            PresentCount = records.Count(record => record.Status is "Present" or "Late"),
            LateCount = records.Count(record => record.Status == "Late"),
            AbsentCount = records.Count(record => record.Status == "Absent"),
            OnLeaveCount = records.Count(record => record.Status == "On leave"),
            AverageWorkedMinutes = completedWorkedMinutes.Count == 0
                ? null
                : (int)Math.Round(completedWorkedMinutes.Average())
        });
    }

    [HttpGet]
    public async Task<ActionResult<AttendanceListResponseDto>> GetAll(
        [FromQuery] DateOnly? date,
        [FromQuery] string? department,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid pagination values.",
                Detail = "Page must be positive and pageSize must be between 1 and 100.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var query = dbContext.AttendanceRecords
            .AsNoTracking()
            .Include(record => record.Employee)
            .AsQueryable();

        if (date.HasValue)
        {
            query = query.Where(record => record.Date == date.Value);
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(record => record.Department == department);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(record => record.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(record =>
                record.Employee.FirstName.Contains(term)
                || record.Employee.LastName.Contains(term)
                || record.Department.Contains(term)
                || record.Shift.Contains(term)
                || (record.Notes != null && record.Notes.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var records = await query
            .OrderByDescending(record => record.Date)
            .ThenBy(record => record.Employee.LastName)
            .ThenBy(record => record.Employee.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new AttendanceListResponseDto
        {
            Items = records.Select(ToResponse).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AttendanceRecordResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceRecordResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var record = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return record is null ? NotFound() : Ok(ToResponse(record));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AttendanceRecordResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordResponseDto>> Create(
        AttendanceRecordRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTimes(request);
        if (validation is not null)
        {
            return validation;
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

        if (await dbContext.AttendanceRecords.AnyAsync(
                item => item.EmployeeId == request.EmployeeId && item.Date == request.Date,
                cancellationToken))
        {
            return DuplicateRecord();
        }

        var record = CreateRecord(employee, request);
        dbContext.AttendanceRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(record).Reference(item => item.Employee).LoadAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = record.Id }, ToResponse(record));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AttendanceRecordResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordResponseDto>> Update(
        int id,
        AttendanceRecordRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTimes(request);
        if (validation is not null)
        {
            return validation;
        }

        var record = await dbContext.AttendanceRecords
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (record is null)
        {
            return NotFound();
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

        if (await dbContext.AttendanceRecords.AnyAsync(
                item => item.Id != id
                    && item.EmployeeId == request.EmployeeId
                    && item.Date == request.Date,
                cancellationToken))
        {
            return DuplicateRecord();
        }

        record.EmployeeId = employee.Id;
        record.Employee = employee;
        ApplyRequest(record, request, employee.Department);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(record));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var record = await dbContext.AttendanceRecords
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (record is null)
        {
            return NotFound();
        }

        dbContext.AttendanceRecords.Remove(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("check-in")]
    public async Task<ActionResult<AttendanceRecordResponseDto>> CheckIn(
        AttendanceCheckRequestDto request,
        CancellationToken cancellationToken)
    {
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

        var today = DateOnly.FromDateTime(DateTime.Now);
        var record = await dbContext.AttendanceRecords
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(
                item => item.EmployeeId == request.EmployeeId && item.Date == today,
                cancellationToken);

        var now = TimeOnly.FromDateTime(DateTime.Now);
        if (record is null)
        {
            record = new AttendanceRecord
            {
                EmployeeId = employee.Id,
                Employee = employee,
                Date = today,
                Department = employee.Department,
                Shift = "Day",
                BreakMinutes = 60,
                Notes = "Quick check-in"
            };
            ApplyCheckIn(record, now);
            dbContext.AttendanceRecords.Add(record);
        }
        else if (record.CheckIn.HasValue)
        {
            return Conflict(new ProblemDetails
            {
                Title = "This employee is already checked in today.",
                Status = StatusCodes.Status409Conflict
            });
        }
        else
        {
            ApplyCheckIn(record, now);
            record.Employee = employee;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(record));
    }

    [HttpPost("check-out")]
    public async Task<ActionResult<AttendanceRecordResponseDto>> CheckOut(
        AttendanceCheckRequestDto request,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var record = await dbContext.AttendanceRecords
            .Include(item => item.Employee)
            .FirstOrDefaultAsync(
                item => item.EmployeeId == request.EmployeeId && item.Date == today,
                cancellationToken);

        if (record is null || !record.CheckIn.HasValue)
        {
            return Conflict(new ProblemDetails
            {
                Title = "The employee has not checked in today.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (record.CheckOut.HasValue)
        {
            return Conflict(new ProblemDetails
            {
                Title = "This employee has already checked out today.",
                Status = StatusCodes.Status409Conflict
            });
        }

        record.CheckOut = TimeOnly.FromDateTime(DateTime.Now);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(record));
    }

    private ActionResult? ValidateTimes(AttendanceRecordRequestDto request)
    {
        if (request.Date == default)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Attendance date is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.CheckOut.HasValue && !request.CheckIn.HasValue)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Check-in time is required when a check-out time is provided.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.CheckIn.HasValue &&
            request.Status is not ("Present" or "Late"))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Only present or late records can include check-in times.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.Status is "Present" or "Late" && !request.CheckIn.HasValue)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Check-in time is required for present or late records.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        return null;
    }

    private static AttendanceRecord CreateRecord(Employee employee, AttendanceRecordRequestDto request)
    {
        var record = new AttendanceRecord { Employee = employee, EmployeeId = employee.Id };
        ApplyRequest(record, request, employee.Department);
        return record;
    }

    private static void ApplyRequest(
        AttendanceRecord record,
        AttendanceRecordRequestDto request,
        string department)
    {
        record.Date = request.Date;
        record.CheckIn = request.CheckIn;
        record.CheckOut = request.CheckOut;
        record.BreakMinutes = request.BreakMinutes;
        record.Status = request.Status;
        record.Shift = request.Shift.Trim();
        record.Notes = request.Notes?.Trim();
        record.Department = department;
    }

    private static void ApplyCheckIn(AttendanceRecord record, TimeOnly time)
    {
        record.CheckIn = time;
        record.CheckOut = null;
        record.Status = time > new TimeOnly(9, 0) ? "Late" : "Present";
        record.BreakMinutes = 60;
        record.Shift = "Day";
        record.Notes = "Quick check-in";
    }

    private static ActionResult DuplicateRecord()
    {
        return new ConflictObjectResult(new ProblemDetails
        {
            Title = "An attendance record already exists for this employee and date.",
            Status = StatusCodes.Status409Conflict
        });
    }

    private static AttendanceRecordResponseDto ToResponse(AttendanceRecord record)
    {
        return new AttendanceRecordResponseDto
        {
            Id = record.Id,
            EmployeeId = record.EmployeeId,
            EmployeeName = $"{record.Employee.FirstName} {record.Employee.LastName}",
            JobTitle = record.Employee.JobTitle,
            Department = record.Department,
            Date = record.Date,
            CheckIn = record.CheckIn,
            CheckOut = record.CheckOut,
            BreakMinutes = record.BreakMinutes,
            WorkedMinutes = GetWorkedMinutes(record),
            Status = record.Status,
            Shift = record.Shift,
            Notes = record.Notes ?? string.Empty
        };
    }

    private static int GetWorkedMinutes(AttendanceRecord record)
    {
        if (!record.CheckIn.HasValue || !record.CheckOut.HasValue)
        {
            return 0;
        }

        var start = record.CheckIn.Value.ToTimeSpan();
        var end = record.CheckOut.Value.ToTimeSpan();
        var elapsed = end >= start ? end - start : end + TimeSpan.FromDays(1) - start;
        return Math.Max(0, (int)elapsed.TotalMinutes - record.BreakMinutes);
    }
}
