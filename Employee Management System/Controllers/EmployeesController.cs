using Employee_Management_System.Data;
using Employee_Management_System.DTOs;
using Employee_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Controllers;

[ApiController]
[Authorize]
[Route("api/employees")]
public class EmployeesController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponseDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? department,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(employee =>
                employee.FirstName.Contains(term)
                || employee.LastName.Contains(term)
                || employee.Email.Contains(term)
                || employee.Department.Contains(term)
                || employee.JobTitle.Contains(term)
                || employee.Location.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(employee => employee.Department == department);
        }

        if (isActive.HasValue)
        {
            query = query.Where(employee => employee.IsActive == isActive.Value);
        }

        var employees = await query
            .OrderBy(employee => employee.LastName)
            .ThenBy(employee => employee.FirstName)
            .ToListAsync(cancellationToken);

        return Ok(employees.Select(ToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return employee is null ? NotFound() : Ok(ToResponse(employee));
    }

    [HttpPost]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponseDto>> Create(
        EmployeeCreateDto request,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Employees.AnyAsync(
                employee => employee.Email == request.Email,
                cancellationToken))
        {
            return Conflict(new ProblemDetails
            {
                Title = "An employee with this email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Department = request.Department.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Location = request.Location.Trim(),
            HireDate = request.HireDate,
            IsActive = request.IsActive
        };

        dbContext.Employees.Add(employee);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, ToResponse(employee));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponseDto>> Update(
        int id,
        EmployeeUpdateDto request,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (employee is null)
        {
            return NotFound();
        }

        if (await dbContext.Employees.AnyAsync(
                item => item.Id != id && item.Email == request.Email,
                cancellationToken))
        {
            return Conflict(new ProblemDetails
            {
                Title = "An employee with this email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = request.Email.Trim();
        employee.Department = request.Department.Trim();
        employee.JobTitle = request.JobTitle.Trim();
        employee.Location = request.Location.Trim();
        employee.HireDate = request.HireDate;
        employee.IsActive = request.IsActive;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(employee));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (employee is null)
        {
            return NotFound();
        }

        employee.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static EmployeeResponseDto ToResponse(Employee employee)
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
}
