using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using Xunit;

namespace ReportIntegrity.Tests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (!SqlAuditDatabase.Availability.Value.Available && Environment.GetEnvironmentVariable("PICASSO_REQUIRE_SQL_TESTS") != "1")
            Skip = SqlAuditDatabase.Availability.Value.Reason;
    }
}

public sealed class AuditClock : TimeProvider
{
    public DateTime Now { get; set; } = new(2026, 1, 16, 12, 0, 0, DateTimeKind.Utc);
    public override DateTimeOffset GetUtcNow() => new(Now);
}

// Uygulama ayarları okunmaz. Yalnız yerel sunucuda, rastgele isimli test DB'sine yazılır.
public sealed class SqlAuditDatabase : IAsyncDisposable
{
    public static readonly Lazy<(bool Available, string Reason)> Availability = new(Probe);
    private const string Prefix = "Picasso_ReportAudit_";
    private static string Server => Environment.GetEnvironmentVariable("PICASSO_TEST_SQLSERVER") ?? @"(localdb)\MSSQLLocalDB";
    private readonly string database = Prefix + Guid.NewGuid().ToString("N");
    public AuditClock Clock { get; } = new();
    public Guid UserA { get; } = Guid.NewGuid();
    public Guid UserB { get; } = Guid.NewGuid();
    public Guid EmployeeA { get; } = Guid.NewGuid();
    public Guid EmployeeB { get; } = Guid.NewGuid();
    public Guid CategoryId { get; } = Guid.NewGuid();
    public Guid Haircut { get; } = Guid.NewGuid();
    public Guid Beard { get; } = Guid.NewGuid();
    private bool created;

    private static SqlConnectionStringBuilder Connection(string db)
    {
        if (!(Server.StartsWith(@"(localdb)\", StringComparison.OrdinalIgnoreCase) || Server.StartsWith(@".\") || Server.StartsWith(@"localhost\", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Only an explicitly local SQL test server is permitted.");
        return new SqlConnectionStringBuilder { DataSource = Server, InitialCatalog = db, IntegratedSecurity = true,
            Encrypt = false, TrustServerCertificate = true, ConnectTimeout = 3, ApplicationName = "Picasso isolated report tests" };
    }
    private static (bool, string) Probe()
    {
        try { using var connection = new SqlConnection(Connection("master").ConnectionString); connection.Open(); return (true, ""); }
        catch (Exception ex) { return (false, "SQL integration NOT RUN: isolated local SQL connection unavailable (" + ex.GetType().Name + "). No production settings or data were used."); }
    }
    public AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Connection(database).ConnectionString).Options);
    public ServiceSessionService Sessions(AppDbContext context) => new(new ServiceSessionRepository(context), new FixedTax(), Clock);
    public ReportService Reports(AppDbContext context) => new(new ReportRepository(context), Clock);
    public UserManager<AppUser> Users(AppDbContext context) => new(new UserStore<AppUser,IdentityRole<Guid>,AppDbContext,Guid>(context),
        Options.Create(new IdentityOptions()),new PasswordHasher<AppUser>(),Array.Empty<IUserValidator<AppUser>>(),Array.Empty<IPasswordValidator<AppUser>>(),
        new UpperInvariantLookupNormalizer(),new IdentityErrorDescriber(),new ServiceCollection().BuildServiceProvider(),NullLogger<UserManager<AppUser>>.Instance);
    public async Task InitializeAsync()
    {
        if (!Availability.Value.Available) throw new InvalidOperationException(Availability.Value.Reason);
        await using (var master = new SqlConnection(Connection("master").ConnectionString)) {
            await master.OpenAsync();
            await new SqlCommand($"CREATE DATABASE [{database}]", master).ExecuteNonQueryAsync(); created = true;
        }
        await using var context = Context();
        // Modelden üretilen DDL yalnız bu yeni test DB'sine uygulanır; migration/EnsureCreated/Migrate yoktur.
        var script = context.Database.GenerateCreateScript();
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase).Where(s => !string.IsNullOrWhiteSpace(s)))
            await context.Database.ExecuteSqlRawAsync(batch);
        context.Users.AddRange(new AppUser { Id=UserA, UserName="audit-a", NormalizedUserName="AUDIT-A", IsActive=true }, new AppUser { Id=UserB, UserName="audit-b", NormalizedUserName="AUDIT-B", IsActive=true });
        var barberRole=Guid.NewGuid();context.Roles.Add(new IdentityRole<Guid>{Id=barberRole,Name="Berber",NormalizedName="BERBER"});
        context.UserRoles.AddRange(new IdentityUserRole<Guid>{UserId=UserA,RoleId=barberRole},new IdentityUserRole<Guid>{UserId=UserB,RoleId=barberRole});
        context.Employees.AddRange(new Employee { Id=EmployeeA, AppUserId=UserA, Name="Alice", IsActive=true }, new Employee { Id=EmployeeB, AppUserId=UserB, Name="Bob", IsActive=true });
        context.ServiceCategories.Add(new ServiceCategory { Id=CategoryId, NameEn="Hair", NameAr="", IsActive=true });
        context.Services.AddRange(new Service { Id=Haircut, ServiceCategoryId=CategoryId, NameEn="Haircut", NameAr="", Price=35m, IsActive=true }, new Service { Id=Beard, ServiceCategoryId=CategoryId, NameEn="Beard", NameAr="", Price=100m, IsActive=true });
        await context.SaveChangesAsync();
    }
    public async ValueTask DisposeAsync()
    {
        if (!created) return;
        if (!Regex.IsMatch(database, "^" + Prefix + "[a-f0-9]{32}$")) throw new InvalidOperationException("Unsafe test DB cleanup target.");
        SqlConnection.ClearAllPools();
        await using var master = new SqlConnection(Connection("master").ConnectionString); await master.OpenAsync();
        await new SqlCommand($"ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]", master).ExecuteNonQueryAsync();
    }
    private sealed class FixedTax : Application.Interfaces.Services.IInvoiceTaxRateService
    {
        public Task<decimal> GetCurrentRateAsync(CancellationToken ct=default) => Task.FromResult(5m);
        public Task UpdateAsync(Application.DTOs.Invoices.TaxRateEditDto dto,CancellationToken ct=default) => throw new NotSupportedException();
        public Task<Application.DTOs.Invoices.InvoiceTaxTotalsDto> CalculateAsync(decimal total,CancellationToken ct=default) => Task.FromResult(InvoiceTaxRateService.CalculateLine(total,5m));
    }
}
