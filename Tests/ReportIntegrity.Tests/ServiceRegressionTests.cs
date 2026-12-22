using Application.DTOs.Reports;
using Application.DTOs.ServiceSessions;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Reflection;
using Xunit;

namespace ReportIntegrity.Tests;

public sealed class ServiceRegressionTests
{
    [Theory]
    [InlineData("20","19.05","0.95")]
    [InlineData("35","33.33","1.67")]
    [InlineData("100","95.24","4.76")]
    [InlineData("200","190.48","9.52")]
    [InlineData("0","0","0")]
    public void Existing_tax_rule_and_decimal_rounding_are_preserved(string gross,string net,string tax)
    {
        var result=InvoiceTaxRateService.CalculateLine(decimal.Parse(gross,CultureInfo.InvariantCulture),5m);
        Assert.Equal(decimal.Parse(net,CultureInfo.InvariantCulture),result.Subtotal);Assert.Equal(decimal.Parse(tax,CultureInfo.InvariantCulture),result.TaxAmount);Assert.Equal(decimal.Parse(gross,CultureInfo.InvariantCulture),result.TotalAmount);
    }
    [Fact]
    public void Historical_ambiguous_cents_are_flagged_instead_of_invented()
    {
        Assert.False(InvoiceTaxRateService.TryRestoreLinePrices(new[]{.10m,.30m},5m,.40m,.02m,.42m,out _,out var ambiguous));Assert.True(ambiguous);
        Assert.True(InvoiceTaxRateService.TryRestoreLinePrices(new[]{33.33m,95.24m},5m,128.57m,6.43m,135m,out var gross,out _));Assert.Equal(new[]{35m,100m},gross);
    }
    [Fact]
    public async Task Add_change_remove_and_repeated_requests_preserve_quantities_and_totals()
    {
        var (service,store)=Create();var id=store.Row!.Id;
        await service.AddItemAsync(store.Owner,id,store.Haircut,2,0);await service.AddItemAsync(store.Owner,id,store.Haircut,2,0);
        Assert.Single(store.Row.Items);Assert.Equal(2,store.Row.Items.Single().Quantity);Assert.Equal(70m,store.Row.TotalAmount);
        await service.AddItemAsync(store.Owner,id,store.Beard,1,0);Assert.Equal(170m,store.Row.TotalAmount);Assert.Equal(161.91m,store.Row.Subtotal);Assert.Equal(8.09m,store.Row.TaxAmount);
        await service.ChangeQuantityAsync(store.Owner,id,store.Haircut,3,2);await service.ChangeQuantityAsync(store.Owner,id,store.Haircut,3,2);Assert.Equal(205m,store.Row.TotalAmount);
        await Assert.ThrowsAsync<ValidationException>(()=>service.ChangeQuantityAsync(store.Owner,id,store.Haircut,4,2));
        await service.RemoveItemAsync(store.Owner,id,store.Haircut);Assert.Single(store.Row.Items);Assert.Equal(100m,store.Row.TotalAmount);
        await service.AddItemAsync(store.Owner,id,store.Haircut,1,0);Assert.Equal(135m,store.Row.TotalAmount);Assert.Equal(128.57m,store.Row.Subtotal);Assert.Equal(6.43m,store.Row.TaxAmount);
    }
    [Theory]
    [InlineData(PaymentMethod.Cash)]
    [InlineData(PaymentMethod.Card)]
    public async Task Partial_and_repeated_completion_create_one_invoice_and_only_the_remaining_payment(PaymentMethod method)
    {
        var (service,store)=Create();var id=store.Row!.Id;
        await service.AddItemAsync(store.Owner,id,store.Beard,1,0);store.Row.Payments.Add(new(){Amount=40m,Method=PaymentMethod.Cash});
        await service.CompleteAsync(store.Owner,id,method);await service.CompleteAsync(store.Owner,id,method);
        Assert.Equal(1,store.InvoiceWrites);Assert.Equal(1,store.PaymentWrites);Assert.Equal(2,store.Row.Payments.Count);Assert.Equal(100m,store.Row.Payments.Sum(p=>p.Amount));Assert.Equal(60m,store.Row.Payments.Last().Amount);
        Assert.Equal(ServiceSessionStatus.Completed,store.Row.Status);Assert.Equal(store.Row.CompletedAt,store.Row.Invoice!.IssuedAt);
        Assert.False(await service.CancelAsync(store.Owner,id));
        await Assert.ThrowsAsync<ValidationException>(()=>service.CompleteAsync(Guid.NewGuid(),id,method));
        await Assert.ThrowsAsync<ValidationException>(()=>service.AddItemAsync(store.Owner,id,store.Beard,1,1));
    }
    [Fact]
    public async Task Overpayment_and_reducing_below_paid_amount_are_rejected()
    {
        var (service,store)=Create();var id=store.Row!.Id;await service.AddItemAsync(store.Owner,id,store.Beard,1,0);
        store.Row.Payments.Add(new(){Amount=110m,Method=PaymentMethod.Cash});
        await Assert.ThrowsAsync<ValidationException>(()=>service.CompleteAsync(store.Owner,id,PaymentMethod.Card));Assert.Equal(0,store.InvoiceWrites);Assert.Equal(0,store.PaymentWrites);
        var (other,paid)=Create();await other.AddItemAsync(paid.Owner,paid.Row!.Id,paid.Beard,1,0);paid.Row.Payments.Add(new(){Amount=50m,Method=PaymentMethod.Cash});
        await Assert.ThrowsAsync<ValidationException>(()=>other.RemoveItemAsync(paid.Owner,paid.Row.Id,paid.Beard));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancel_is_owned_open_only_and_refuses_an_invoice(bool populated)
    {
        var (service,store)=Create();var id=store.Row!.Id;if(populated)await service.AddItemAsync(store.Owner,id,store.Beard,1,0);
        Assert.False(await service.CancelAsync(Guid.NewGuid(),id));Assert.False(await service.CancelAsync(store.Owner,Guid.NewGuid()));
        store.Row.Invoice=new(){InvoiceNumber="inconsistent-open-invoice"};await Assert.ThrowsAsync<ValidationException>(()=>service.CancelAsync(store.Owner,id));Assert.NotNull(store.Row);
        store.Row.Invoice=null;Assert.True(await service.CancelAsync(store.Owner,id));Assert.Null(store.Row);Assert.False(await service.CancelAsync(store.Owner,id));
    }
    [Theory]
    [InlineData(ReportType.Daily,2026,2,1)]
    [InlineData(ReportType.Monthly,2026,2,1)]
    [InlineData(ReportType.Yearly,2026,1,1)]
    public async Task Report_uses_Abu_Dhabi_period_and_separate_completion_asof(ReportType type,int year,int month,int day)
    {
        var repo=DispatchProxy.Create<IReportRepository,PeriodStore>();var store=(PeriodStore)(object)repo;
        var clock=new AuditClock{Now=new DateTime(2026,2,1,7,23,0,DateTimeKind.Utc)};
        var result=await new ReportService(repo,clock).GetReportAsync(new(){Type=type,Date=new(year,month,day),Month=month,Year=year});
        Assert.Equal(new DateTime(year,month,day).AddHours(-4),store.Start);
        Assert.Equal(clock.Now,store.End);Assert.Equal(clock.Now,store.AsOf);Assert.True(result.IsPartial);
        Assert.Equal(100m,result.CollectedAmount);Assert.Equal(5m,result.AllocatedAmount);Assert.Equal(95m,result.AmountAfterAllocation);
        Assert.Equal(100m,result.Totals.GrossRevenue);Assert.Equal(95.24m,result.Totals.NetRevenue);Assert.Equal(4.76m,result.Totals.Tax);
        Assert.Empty(result.Employees);Assert.Empty(result.MostServicesEmployees);
    }
    [Fact]
    public async Task Past_period_keeps_now_asof_for_cross_midnight_collections()
    {
        var repo=DispatchProxy.Create<IReportRepository,PeriodStore>();var store=(PeriodStore)(object)repo;var clock=new AuditClock();
        await new ReportService(repo,clock).GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,1)});
        Assert.Equal(new DateTime(2026,1,1,20,0,0,DateTimeKind.Utc),store.End);Assert.Equal(clock.Now,store.AsOf);Assert.True(store.AsOf>store.End);
    }
    [Fact]
    public async Task Future_and_invalid_periods_fail_before_repository_calls()
    {
        var repo=DispatchProxy.Create<IReportRepository,PeriodStore>();var clock=new AuditClock();
        var service=new ReportService(repo,clock);
        await Assert.ThrowsAsync<ValidationException>(()=>service.GetReportAsync(new(){Type=ReportType.Daily,Date=new(2027,1,1)}));
        await Assert.ThrowsAsync<ValidationException>(()=>service.GetReportAsync(new(){Type=ReportType.Monthly,Month=13,Year=2026}));
        Assert.Equal(0,((PeriodStore)(object)repo).Calls);
    }
    [Fact]
    public void Mutating_and_reporting_routes_keep_role_and_antiforgery_guards()
    {
        var reports=typeof(PicassoSystem.Areas.Admin.Controllers.ReportsController);Assert.Equal("Admin",reports.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        var barber=typeof(PicassoSystem.Areas.Berber.Controllers.HomeController);Assert.Equal("Berber",barber.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        foreach(var action in new[]{"Cancel","Complete","AddItem","ChangeQuantity","Start"}) {Assert.NotNull(barber.GetMethod(action)!.GetCustomAttribute<HttpPostAttribute>());Assert.NotNull(barber.GetMethod(action)!.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());}
        Assert.Equal("Admin,Berber",typeof(PicassoSystem.Controllers.InvoicesController).GetCustomAttribute<AuthorizeAttribute>()!.Roles);
    }
    [Fact]
    public async Task Admin_invoice_hides_deleted_names_without_changing_amounts()
    {
        var service=DispatchProxy.Create<Application.Interfaces.Services.IInvoiceService,DeletedInvoiceStore>();
        var controller=new PicassoSystem.Controllers.InvoicesController(service);
        var identity=new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role,"Admin")},"Test");
        controller.ControllerContext=new ControllerContext { HttpContext=new Microsoft.AspNetCore.Http.DefaultHttpContext { User=new System.Security.Claims.ClaimsPrincipal(identity) } };
        var view=Assert.IsType<ViewResult>(await controller.Details(Guid.NewGuid()));
        var invoice=Assert.IsType<Application.DTOs.Invoices.InvoiceDetailDto>(view.Model);
        Assert.Equal("—",invoice.EmployeeName);Assert.Equal("—",invoice.Items[0].NameEn);Assert.Equal(100m,invoice.TotalAmount);Assert.Equal(100m,invoice.Items[0].Amount);
    }
    [Fact]
    public async Task Deleting_service_preserves_entity_and_hides_it()
    {
        var repository=DispatchProxy.Create<IServiceRepository,HistoryStore>();var data=(HistoryStore)(object)repository;
        var category=DispatchProxy.Create<IServiceCategoryRepository,HistoryStore>();
        var service=new ServiceService(repository,category);
        Assert.True(await service.HardDeleteAsync(data.Service.Id));
        Assert.False(data.Service.IsActive);Assert.Equal(1,data.Saves);
    }
    [Fact]
    public async Task Historical_service_cannot_be_renamed_but_price_and_active_flag_can_change()
    {
        var repository=DispatchProxy.Create<IServiceRepository,HistoryStore>();var data=(HistoryStore)(object)repository;
        var category=DispatchProxy.Create<IServiceCategoryRepository,HistoryStore>();
        var service=new ServiceService(repository,category);
        await Assert.ThrowsAsync<ValidationException>(()=>service.UpdateAsync(data.Service.Id,new(){NameEn="New name",ServiceCategoryId=data.Service.ServiceCategoryId,Price=999m}));
        Assert.Equal("Original",data.Service.NameEn);Assert.Equal(100m,data.Service.Price);Assert.Equal(0,data.Saves);
        Assert.True(await service.UpdateAsync(data.Service.Id,new(){NameEn="Original",NameAr="",ServiceCategoryId=data.Service.ServiceCategoryId,Price=999m,IsActive=false}));
        Assert.Equal(999m,data.Service.Price);Assert.False(data.Service.IsActive);Assert.Equal(1,data.Saves);
    }
    private static (ServiceSessionService,SessionStore) Create()
    {
        var repo=DispatchProxy.Create<IServiceSessionRepository,SessionStore>();return(new ServiceSessionService(repo,null!,new AuditClock()),(SessionStore)(object)repo);
    }
    [Theory]
    [InlineData(2,70)]
    [InlineData(4,140)]
    [InlineData(10,350)]
    public async Task Direct_quantity_accepts_multiple_units_and_multiplies_price(int quantity,int total)
    {
        var (service,store)=Create();var id=store.Row!.Id;
        await service.ChangeQuantityAsync(store.Owner,id,store.Haircut,quantity,0);
        Assert.Equal(quantity,store.Row.Items.Single().Quantity);Assert.Equal((decimal)total,store.Row.TotalAmount);
        await service.ChangeQuantityAsync(store.Owner,id,store.Haircut,10,quantity);Assert.Equal(350m,store.Row.TotalAmount);
        await service.ChangeQuantityAsync(store.Owner,id,store.Haircut,2,10);Assert.Equal(70m,store.Row.TotalAmount);
    }
}

public class DeletedInvoiceStore : DispatchProxy
{
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        if(method!.Name=="GetByIdAsync") return Task.FromResult<Application.DTOs.Invoices.InvoiceDetailDto?>(new() { EmployeeName="Deleted barber",EmployeeIsActive=false,TotalAmount=100m,Items=new[]{new Application.DTOs.Invoices.InvoiceItemDto { NameEn="Deleted service",IsActive=false,Amount=100m }} });
        throw new InvalidOperationException(method.Name);
    }
}

public class SessionStore : DispatchProxy
{
    public Guid Owner=Guid.NewGuid(),Haircut=Guid.NewGuid(),Beard=Guid.NewGuid();public ServiceSession? Row=new(){TaxRate=5m};public int InvoiceWrites,PaymentWrites;
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        switch(method!.Name) {
            case "BeginTransactionAsync":return Task.FromResult<DbTransaction>(new TestTransaction());
            case "GetOpenTrackedAsync":return Task.FromResult((Guid)args![0]! ==Owner&&Row?.Status==ServiceSessionStatus.Open?Row:null);
            case "GetServiceAsync":return Task.FromResult<Service?>(new(){Id=(Guid)args![0]!,Price=(Guid)args[0]! ==Haircut?35m:100m,IsActive=true});
            case "AddItemAsync":return Task.CompletedTask;
            case "RemoveItem":return null;
            case "SaveChangesAsync":return Task.CompletedTask;
            case "HasInvoiceAsync":return Task.FromResult(Row?.Invoice!=null);
            case "IsCompletedByUserAsync":return Task.FromResult((Guid)args![0]! ==Owner&&Row?.Id==(Guid)args[1]!&&Row.Status==ServiceSessionStatus.Completed&&Row.Invoice!=null);
            case "GetNextInvoiceNumberAsync":return Task.FromResult("INV-000001");
            case "AddInvoiceAsync":Row!.Invoice=(Invoice)args![0]!;InvoiceWrites++;return Task.CompletedTask;
            case "AddPaymentAsync":Row!.Payments.Add((Payment)args![0]!);PaymentWrites++;return Task.CompletedTask;
            case "RemoveOpenSession":Row=null;return null;
            default:throw new InvalidOperationException("Unexpected operation "+method.Name);
        }
    }
}
public sealed class TestTransaction : DbTransaction
{
    public override IsolationLevel IsolationLevel=>IsolationLevel.Serializable;protected override DbConnection? DbConnection=>null;
    public override void Commit(){}public override void Rollback(){}public override Task CommitAsync(CancellationToken ct=default)=>Task.CompletedTask;
}
public class PeriodStore : DispatchProxy
{
    public DateTime Start,End,AsOf;public int Calls;
    protected override object? Invoke(MethodInfo? method,object?[]? args)
    {
        Calls++;
        switch(method!.Name) {
            case "BeginReadTransactionAsync":return Task.FromResult<DbTransaction>(new TestTransaction());
            case "GetRevenueAsync":Start=(DateTime)args![1]!;End=(DateTime)args[2]!;return Task.FromResult<IReadOnlyList<ReportBucketDto>>(new[]{new ReportBucketDto{Bucket=1,NetRevenue=95.24m,Tax=4.76m,GrossRevenue=100m}});
            case "GetPaymentsAsync":AsOf=(DateTime)args![3]!;return Task.FromResult<IReadOnlyList<ReportBucketDto>>(new[]{new ReportBucketDto{Bucket=1,Cash=40m,Card=60m}});
            case "GetEmployeeRevenueAsync":case "GetEmployeeQuantitiesAsync":return Task.FromResult<IReadOnlyList<EmployeePerformanceDto>>(Array.Empty<EmployeePerformanceDto>());
            case "GetTopServicesAsync":return Task.FromResult<IReadOnlyList<ServiceAnalysisDto>>(Array.Empty<ServiceAnalysisDto>());
            case "GetBusyHoursAsync":Assert.Equal(AsOf,(DateTime)args![2]!);return Task.FromResult<IReadOnlyList<BusyHourDto>>(Array.Empty<BusyHourDto>());
            default:throw new InvalidOperationException(method.Name);
        }
    }
}
public class HistoryStore : DispatchProxy
{
    public Service Service=new(){NameEn="Original",NameAr="",Price=100m,ServiceCategoryId=Guid.NewGuid(),IsActive=true};public int Saves;
    protected override object? Invoke(MethodInfo? method,object?[]? args) => method!.Name switch {
        "GetTrackedByIdAsync"=>Task.FromResult<Service?>(Service),
        "GetByIdAsync"=>Task.FromResult<Application.DTOs.ServiceCategories.ServiceCategoryEditDto?>(new(){NameEn="Category"}),
        "HasHistoryAsync"=>Task.FromResult(true),
        "SaveChangesAsync"=>Saved(),
        _=>throw new InvalidOperationException(method.Name)
    };
    private Task Saved(){Saves++;return Task.CompletedTask;}
}
