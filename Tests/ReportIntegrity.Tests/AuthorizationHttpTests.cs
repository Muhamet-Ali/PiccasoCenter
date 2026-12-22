using Application.DTOs.Reports;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Xunit;

namespace ReportIntegrity.Tests;

public sealed class AuthorizationHttpTests
{
    [Fact]
    public async Task Actual_MVC_authorization_denies_foreign_roles_and_allows_admin_report()
    {
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Development"});
        builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(PicassoSystem.Areas.Admin.Controllers.ReportsController).Assembly);
        builder.Services.AddLocalization(o=>o.ResourcesPath="Resources");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSingleton<IReportService,EmptyReportService>();
        builder.Services.AddSingleton<IEmployeeService,EmptyEmployeeService>();
        builder.Services.AddAuthentication("Audit").AddScheme<AuthenticationSchemeOptions,AuditAuth>("Audit",_=>{});builder.Services.AddAuthorization();
        await using var app=builder.Build();app.UseRouting();app.UseAuthentication();app.UseAuthorization();
        app.MapControllerRoute("areas","{area:exists}/{controller=Home}/{action=Index}/{id?}");app.MapControllerRoute("default","{controller=Home}/{action=Index}/{id?}");
        await app.StartAsync();
        try {
            var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri(address)};
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/Admin/Reports")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/Invoices/Details/"+Guid.NewGuid())).StatusCode);
            client.DefaultRequestHeaders.Add("X-Audit-Role","Berber");
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/Admin/Reports")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await client.PostAsync("/Admin/Services/HardDelete/"+Guid.NewGuid(),new StringContent(""))).StatusCode);
            client.DefaultRequestHeaders.Remove("X-Audit-Role");client.DefaultRequestHeaders.Add("X-Audit-Role","Admin");
            Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/Admin/Reports")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.PostAsync("/Berber/Home/Cancel",new StringContent(""))).StatusCode);
        }
        finally {await app.StopAsync();}
    }
    private sealed class EmptyReportService:IReportService
    {
        public Task<decimal> GetTotalTaxAsync(CancellationToken ct=default)=>Task.FromResult(0m);
        public Task<ReportDto> GetReportAsync(ReportRequestDto request,CancellationToken ct=default)=>Task.FromResult(new ReportDto{Request=request});
        public Task<RevenueTrendDto> GetRevenueTrendAsync(CancellationToken ct=default)=>Task.FromResult(new RevenueTrendDto());
        public Task<ReportOverviewDto> GetOverviewAsync(CancellationToken ct=default)=>Task.FromResult(new ReportOverviewDto());
        public Task<IReadOnlyList<EmployeePerformanceDto>> GetEmployeeRevenueAsync(DateTime start,DateTime end,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<EmployeePerformanceDto>>(Array.Empty<EmployeePerformanceDto>());
    }
    private sealed class EmptyEmployeeService:IEmployeeService
    {
        public Task<IReadOnlyList<Application.DTOs.Employees.EmployeeListDto>> GetAllAsync(CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Application.DTOs.Employees.EmployeeListDto>>(Array.Empty<Application.DTOs.Employees.EmployeeListDto>());
        public Task<IReadOnlyList<Application.DTOs.Employees.EmployeeActivityDto>> GetMonthlyActivityAsync(CancellationToken ct=default)=>throw new NotImplementedException();
        public Task<Application.DTOs.Employees.EmployeeEditDto?> GetByIdAsync(Guid id,CancellationToken ct=default)=>throw new NotImplementedException();
        public Task<Application.DTOs.Employees.EmployeeDetailDto?> GetDetailsByIdAsync(Guid id,CancellationToken ct=default)=>throw new NotImplementedException();
        public Task<Microsoft.AspNetCore.Identity.IdentityResult> CreateAsync(Application.DTOs.Employees.EmployeeEditDto dto,CancellationToken ct=default)=>throw new NotImplementedException();
        public Task<Microsoft.AspNetCore.Identity.IdentityResult> UpdateAsync(Guid id,Application.DTOs.Employees.EmployeeEditDto dto,CancellationToken ct=default)=>throw new NotImplementedException();
        public Task<Microsoft.AspNetCore.Identity.IdentityResult> DeleteAsync(Guid id,CancellationToken ct=default)=>throw new NotImplementedException();
    }
    private sealed class AuditAuth:AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public AuditAuth(IOptionsMonitor<AuthenticationSchemeOptions> options,ILoggerFactory logger,UrlEncoder encoder):base(options,logger,encoder){}
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var role=Request.Headers["X-Audit-Role"].ToString();if(role.Length==0)return Task.FromResult(AuthenticateResult.NoResult());
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,Guid.NewGuid().ToString()),new Claim(ClaimTypes.Role,role)},"Audit")),"Audit")));
        }
    }
}
