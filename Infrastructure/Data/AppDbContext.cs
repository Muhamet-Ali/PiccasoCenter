using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceSession> ServiceSessions => Set<ServiceSession>();
    public DbSet<ServiceSessionItem> ServiceSessionItems => Set<ServiceSessionItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceTaxSetting> InvoiceTaxSettings => Set<InvoiceTaxSetting>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InvoiceTaxSetting>(builder =>
        {
            builder.ToTable("InvoiceTaxSettings", t => t.HasCheckConstraint("CK_InvoiceTaxSettings_TaxRate", "[TaxRate] >= 0 AND [TaxRate] <= 100"));
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.TaxRate).HasPrecision(5, 2).HasDefaultValue(5m);
        });

        modelBuilder.Entity<Employee>(builder =>
        {
            builder.ToTable("Employees");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.Name).IsRequired().IsUnicode().HasMaxLength(200);
            builder.HasOne<AppUser>().WithOne().HasForeignKey<Employee>(e => e.AppUserId)
                .IsRequired().OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(e => e.AppUserId).IsUnique();
        });

        modelBuilder.Entity<ServiceCategory>(builder =>
        {
            builder.ToTable("ServiceCategories");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.NameEn).IsRequired().IsUnicode().HasMaxLength(200);
            builder.Property(e => e.NameAr).IsRequired().IsUnicode().HasMaxLength(200);
        });

        modelBuilder.Entity<Service>(builder =>
        {
            builder.ToTable("Services", t => t.HasCheckConstraint("CK_Services_Price", "[Price] >= 0"));
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.NameEn).IsRequired().IsUnicode().HasMaxLength(200);
            builder.Property(e => e.NameAr).IsRequired().IsUnicode().HasMaxLength(200);
            builder.Property(e => e.Price).HasPrecision(18, 2);
            builder.HasOne(e => e.ServiceCategory).WithMany(e => e.Services)
                .HasForeignKey(e => e.ServiceCategoryId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ServiceSession>(builder =>
        {
            builder.ToTable("ServiceSessions", t =>
            {
                t.HasCheckConstraint("CK_ServiceSessions_Amounts", "[Subtotal] >= 0 AND [TaxAmount] >= 0 AND [TotalAmount] >= 0");
                t.HasCheckConstraint("CK_ServiceSessions_TaxRate", "[TaxRate] >= 0 AND [TaxRate] <= 100");
                t.HasCheckConstraint("CK_ServiceSessions_CompletedAt", "[CompletedAt] IS NULL OR [CompletedAt] >= [StartedAt]");
                t.HasCheckConstraint("CK_ServiceSessions_Status", "[Status] IN (1, 2, 3)");
            });
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.CustomerName).IsUnicode().HasMaxLength(200).IsRequired(false);
            builder.Property(e => e.StartedAt).HasColumnType("datetime2");
            builder.Property(e => e.CompletedAt).HasColumnType("datetime2");
            builder.Property(e => e.Status).HasConversion<int>();
            builder.Property(e => e.Subtotal).HasPrecision(18, 2);
            builder.Property(e => e.TaxRate).HasPrecision(5, 2);
            builder.Property(e => e.TaxAmount).HasPrecision(18, 2);
            builder.Property(e => e.TotalAmount).HasPrecision(18, 2);
            builder.HasOne(e => e.Employee).WithMany(e => e.ServiceSessions)
                .HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.NoAction);
            // The composite index also covers lookups by EmployeeId; no separate index is needed.
            builder.HasIndex(e => new { e.EmployeeId, e.CompletedAt });
            builder.HasIndex(e => e.CompletedAt);
        });

        modelBuilder.Entity<ServiceSessionItem>(builder =>
        {
            builder.ToTable("ServiceSessionItems", t =>
            {
                t.HasCheckConstraint("CK_ServiceSessionItems_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_ServiceSessionItems_Amount", "[Amount] >= 0");
            });
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.HasOne(e => e.ServiceSession).WithMany(e => e.Items)
                .HasForeignKey(e => e.ServiceSessionId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(e => e.Service).WithMany()
                .HasForeignKey(e => e.ServiceId).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(e => new { e.ServiceSessionId, e.ServiceId }).IsUnique();
        });

        modelBuilder.Entity<Payment>(builder =>
        {
            builder.ToTable("Payments", t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
                t.HasCheckConstraint("CK_Payments_Method", "[Method] IN (1, 2)");
            });
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.Amount).HasPrecision(18, 2);
            builder.Property(e => e.Method).HasConversion<int>();
            builder.Property(e => e.PaidAt).HasColumnType("datetime2");
            builder.HasOne(e => e.ServiceSession).WithMany(e => e.Payments)
                .HasForeignKey(e => e.ServiceSessionId).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(e => e.PaidAt);
        });

        modelBuilder.Entity<Invoice>(builder =>
        {
            builder.ToTable("Invoices");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.InvoiceNumber).IsRequired().IsUnicode().HasMaxLength(50);
            builder.Property(e => e.IssuedAt).HasColumnType("datetime2");
            builder.HasIndex(e => e.InvoiceNumber).IsUnique();
            builder.HasOne(e => e.ServiceSession).WithOne(e => e.Invoice)
                .HasForeignKey<Invoice>(e => e.ServiceSessionId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Appointment>(builder =>
        {
            builder.ToTable("Appointments", t => t.HasCheckConstraint("CK_Appointments_TimeRange", "[EndsAt] > [StartsAt]"));
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.Property(e => e.CreatedAt).HasColumnType("datetime2");
            builder.Property(e => e.UpdatedAt).HasColumnType("datetime2");
            builder.Property(e => e.StartsAt).HasColumnType("datetime2");
            builder.Property(e => e.EndsAt).HasColumnType("datetime2");
            builder.Property(e => e.CustomerName).IsUnicode().HasMaxLength(200).IsRequired(false);
            builder.Property(e => e.CustomerPhone).IsUnicode(false).HasMaxLength(30).IsRequired(false);
            builder.HasOne(e => e.Employee).WithMany(e => e.Appointments)
                .HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(e => new { e.EmployeeId, e.StartsAt });
        });
    }
}
