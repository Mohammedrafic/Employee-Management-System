using Employee_Management_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Product> Products => Set<Product>();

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
    }
}
