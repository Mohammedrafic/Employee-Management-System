using Employee_Management_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(employee => employee.Id);

            entity.Property(employee => employee.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(employee => employee.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(employee => employee.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(employee => employee.Email)
                .IsUnique();

            entity.Property(employee => employee.Department)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(employee => employee.JobTitle)
                .IsRequired()
                .HasMaxLength(100)
                .HasDefaultValue(string.Empty);

            entity.Property(employee => employee.Location)
                .IsRequired()
                .HasMaxLength(100)
                .HasDefaultValue(string.Empty);

            entity.Property(employee => employee.HireDate)
                .IsRequired();

            entity.Property(employee => employee.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        });

        modelBuilder.Entity<Product>(product =>
        {
            product.HasKey(item => item.Id);

            product.Property(item => item.Name)
                .IsRequired()
                .HasMaxLength(200);

            product.Property(item => item.Description)
                .HasMaxLength(2000);

            product.Property(item => item.Price)
                .HasPrecision(18, 2)
                .IsRequired();

            product.Property(item => item.CreatedDate)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<ApplicationUser>(user =>
        {
            user.HasKey(item => item.Id);
            user.Property(item => item.UserName).IsRequired().HasMaxLength(256);
            user.Property(item => item.NormalizedUserName).IsRequired().HasMaxLength(256);
            user.Property(item => item.DisplayName).IsRequired().HasMaxLength(200);
            user.Property(item => item.Email).HasMaxLength(256);
            user.Property(item => item.PasswordHash).HasMaxLength(1000);
            user.Property(item => item.GoogleSubject).HasMaxLength(256);
            user.HasIndex(item => item.NormalizedUserName).IsUnique();
            user.HasIndex(item => item.GoogleSubject)
                .IsUnique()
                .HasFilter("[GoogleSubject] IS NOT NULL");
        });

        modelBuilder.Entity<AttendanceRecord>(record =>
        {
            record.HasKey(item => item.Id);
            record.Property(item => item.Department).IsRequired().HasMaxLength(100);
            record.Property(item => item.Status).IsRequired().HasMaxLength(20);
            record.Property(item => item.Shift).IsRequired().HasMaxLength(50);
            record.Property(item => item.Notes).HasMaxLength(300);
            record.HasIndex(item => new { item.EmployeeId, item.Date }).IsUnique();
            record.HasOne(item => item.Employee)
                .WithMany()
                .HasForeignKey(item => item.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveRequest>(request =>
        {
            request.HasKey(item => item.Id);
            request.Property(item => item.Type).IsRequired().HasMaxLength(100);
            request.Property(item => item.Status).IsRequired().HasMaxLength(20);
            request.Property(item => item.Notes).HasMaxLength(1000);
            request.HasOne(item => item.Employee)
                .WithMany()
                .HasForeignKey(item => item.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
