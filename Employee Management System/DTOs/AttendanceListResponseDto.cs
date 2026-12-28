namespace Employee_Management_System.DTOs;

public class AttendanceListResponseDto
{
    public IReadOnlyList<AttendanceRecordResponseDto> Items { get; set; } = [];

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
