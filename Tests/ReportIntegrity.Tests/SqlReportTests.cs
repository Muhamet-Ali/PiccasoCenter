using Application.DTOs.Reports;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace ReportIntegrity.Tests;

public sealed class SqlReportTests
{
    private static DateTime Utc(int y,int m,int d,int h=0,int min=0) => new(y,m,d,h,min,0,DateTimeKind.Utc);
    private static ServiceSession Closed(SqlAuditDatabase db, Guid employee, decimal gross, decimal net, decimal tax, DateTime at)
        => new() { EmployeeId=employee, Status=ServiceSessionStatus.Completed, StartedAt=at.AddHours(-1), CompletedAt=at,
            TaxRate=5m, TotalAmount=gross, Subtotal=net, TaxAmount=tax,
            Invoice=new Invoice { InvoiceNumber="AUDIT-"+Guid.NewGuid().ToString("N"), IssuedAt=at } };

    [SqlFact]
    public async Task Real_queries_exclude_open_cancelled_deleted_and_do_not_multiply_joins()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();
        Guid deleted;
        await using(var c=db.Context()) {
            var a=Closed(db,db.EmployeeA,135m,128.57m,6.43m,Utc(2026,1,15,10));
            a.Items.Add(new(){ServiceId=db.Haircut,Quantity=1,Amount=33.33m});a.Items.Add(new(){ServiceId=db.Beard,Quantity=1,Amount=95.24m});
            a.Payments.Add(new(){Amount=50m,Method=PaymentMethod.Cash,PaidAt=Utc(2026,1,15,9)});a.Payments.Add(new(){Amount=85m,Method=PaymentMethod.Card,PaidAt=Utc(2026,1,15,10)});
            var b=Closed(db,db.EmployeeB,200m,190.48m,9.52m,Utc(2026,1,15,11));
            b.Items.Add(new(){ServiceId=db.Beard,Quantity=2,Amount=190.48m});b.Payments.Add(new(){Amount=200m,Method=PaymentMethod.Cash,PaidAt=Utc(2026,1,15,11)});
            var open=new ServiceSession{EmployeeId=db.EmployeeA,StartedAt=Utc(2026,1,15,12),TaxRate=5m,TotalAmount=100m,Subtotal=95.24m,TaxAmount=4.76m};
            open.Items.Add(new(){ServiceId=db.Beard,Quantity=1,Amount=95.24m});open.Payments.Add(new(){Amount=10m,Method=PaymentMethod.Cash,PaidAt=Utc(2026,1,15,12)});deleted=open.Id;
            var cancelled=new ServiceSession{EmployeeId=db.EmployeeB,Status=ServiceSessionStatus.Cancelled,StartedAt=Utc(2026,1,15,12),TaxRate=5m,TotalAmount=300m,Subtotal=285.71m,TaxAmount=14.29m};
            cancelled.Items.Add(new(){ServiceId=db.Beard,Quantity=3,Amount=285.71m});cancelled.Payments.Add(new(){Amount=300m,Method=PaymentMethod.Card,PaidAt=Utc(2026,1,15,12)});
            c.ServiceSessions.AddRange(a,b,open,cancelled);await c.SaveChangesAsync();
        }
        await using(var c=db.Context())Assert.True(await db.Sessions(c).CancelAsync(db.UserA,deleted));
        await using(var c=db.Context()) {
            Assert.False(await c.ServiceSessions.AnyAsync(s=>s.Id==deleted));Assert.False(await c.ServiceSessionItems.AnyAsync(i=>i.ServiceSessionId==deleted));Assert.False(await c.Payments.AnyAsync(p=>p.ServiceSessionId==deleted));
            var report=await db.Reports(c).GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,15)});
            // Bağımsız beklenenler: 135+200; 128.57+190.48; 6.43+9.52; cash=50+200, card=85.
            Assert.Equal(335m,report.Totals.GrossRevenue);Assert.Equal(319.05m,report.Totals.NetRevenue);Assert.Equal(15.95m,report.Totals.Tax);
            Assert.Equal(250m,report.Totals.Cash);Assert.Equal(85m,report.Totals.Card);Assert.Equal(2,report.Totals.InvoiceCount);
            Assert.Equal(db.EmployeeB,report.Employees[0].EmployeeId);Assert.Equal(200m,report.Employees[0].AverageInvoiceAmount);Assert.Equal(2,report.Employees[0].TotalQuantity);
            Assert.Equal(135m,report.Employees[1].AverageInvoiceAmount);Assert.Equal(2,report.Employees[1].TotalQuantity);
            Assert.Equal(db.Beard,report.TopServices[0].ServiceId);Assert.Equal(3,report.TopServices[0].Quantity);Assert.Equal(285.72m,report.TopServices[0].NetRevenue);
            Assert.Equal(2,report.BusyHours.Sum(h=>h.TransactionCount));
            Assert.Equal(335m,await c.Invoices.Where(i=>i.ServiceSession.Status==ServiceSessionStatus.Completed).SumAsync(i=>i.ServiceSession.TotalAmount));
            var summary=await new InvoiceRepository(c).GetDashboardSummaryAsync();Assert.Equal(335m,summary.GrossRevenue);Assert.Equal(319.05m,summary.EmployeeRevenue);Assert.Equal(2,summary.InvoiceCount);
        }
    }

    [SqlFact]
    public async Task Real_mutations_quantities_prices_partial_payments_and_repeated_completion_reconcile()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();Guid id;
        await using(var c=db.Context()) {
            var service=db.Sessions(c);await service.StartAsync(db.UserA,null);await service.StartAsync(db.UserA,null);
            id=(await service.GetDashboardAsync(db.UserA))!.Session!.Id;
            await service.AddItemAsync(db.UserA,id,db.Haircut,2,0);await service.AddItemAsync(db.UserA,id,db.Haircut,2,0);
            await service.AddItemAsync(db.UserA,id,db.Beard,1,0);
            var bill=(await service.GetDashboardAsync(db.UserA))!.Session!;Assert.Equal(170m,bill.TotalAmount);Assert.Equal(161.91m,bill.Subtotal);Assert.Equal(8.09m,bill.TaxAmount);
            await service.ChangeQuantityAsync(db.UserA,id,db.Haircut,3,2);await service.ChangeQuantityAsync(db.UserA,id,db.Haircut,3,2);
            bill=(await service.GetDashboardAsync(db.UserA))!.Session!;Assert.Equal(205m,bill.TotalAmount);Assert.Equal(195.24m,bill.Subtotal);Assert.Equal(9.76m,bill.TaxAmount);
            await service.RemoveItemAsync(db.UserA,id,db.Haircut);await service.AddItemAsync(db.UserA,id,db.Haircut,1,0);
            c.Payments.Add(new(){ServiceSessionId=id,Amount=50m,Method=PaymentMethod.Cash,PaidAt=db.Clock.Now.AddMinutes(-5)});await c.SaveChangesAsync();
            await service.CompleteAsync(db.UserA,id,PaymentMethod.Card);await service.CompleteAsync(db.UserA,id,PaymentMethod.Card);
            Assert.Null(c.Database.CurrentTransaction);Assert.Null((await service.GetDashboardAsync(db.UserA))!.Session);
            Assert.Equal(1,await c.Invoices.CountAsync(i=>i.ServiceSessionId==id));Assert.Equal(2,await c.Payments.CountAsync(p=>p.ServiceSessionId==id));Assert.Equal(135m,await c.Payments.Where(p=>p.ServiceSessionId==id).SumAsync(p=>p.Amount));
        }
        db.Clock.Now=db.Clock.Now.AddSeconds(1);
        await using(var c=db.Context()) {
            var invoice=await new InvoiceService(new InvoiceRepository(c)).GetCompletedBySessionIdAsync(id,db.UserA);
            Assert.NotNull(invoice);Assert.Null(invoice.VatWarning);Assert.Equal(135m,invoice.TotalAmount);Assert.Equal(new[]{35m,100m},invoice.Items.Select(i=>i.PriceIncludingVat!.Value).OrderBy(x=>x));
            Assert.Null(await new InvoiceService(new InvoiceRepository(c)).GetByIdAsync(invoice.Id,db.UserB));
            var report=await db.Reports(c).GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,16)});
            Assert.Equal(135m,report.Totals.GrossRevenue);Assert.Equal(128.57m,report.Totals.NetRevenue);Assert.Equal(6.43m,report.Totals.Tax);Assert.Equal(50m,report.Totals.Cash);Assert.Equal(85m,report.Totals.Card);
        }
    }

    [SqlFact]
    public async Task Real_parallel_start_quantity_complete_and_cancel_have_no_duplicates()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();
        await Task.WhenAll(Enumerable.Range(0,4).Select(async _=>{await using var c=db.Context();await db.Sessions(c).StartAsync(db.UserA,null);}));
        Guid id;await using(var c=db.Context()){Assert.Equal(1,await c.ServiceSessions.CountAsync());id=await c.ServiceSessions.Select(s=>s.Id).SingleAsync();}
        await Task.WhenAll(Enumerable.Range(0,4).Select(async _=>{await using var c=db.Context();await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Haircut,1,0);}));
        await Task.WhenAll(new[]{PaymentMethod.Cash,PaymentMethod.Card}.Select(async method=>{await using var c=db.Context();await db.Sessions(c).CompleteAsync(db.UserA,id,method);}));
        await using(var c=db.Context()) {
            Assert.Equal(1,await c.Invoices.CountAsync());Assert.Equal(1,await c.Payments.CountAsync());Assert.Equal(35m,await c.Payments.SumAsync(p=>p.Amount));Assert.Equal(1,await c.ServiceSessionItems.SumAsync(i=>i.Quantity));
            Assert.False(await db.Sessions(c).CancelAsync(db.UserA,id));
        }
        await using(var c=db.Context()){await db.Sessions(c).StartAsync(db.UserB,null);id=(await db.Sessions(c).GetDashboardAsync(db.UserB))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(db.UserB,id,db.Beard,1,0);}
        var cancel=Task.Run(async()=>{await using var c=db.Context();return await db.Sessions(c).CancelAsync(db.UserB,id);});
        var complete=Task.Run(async()=>{await using var c=db.Context();try{await db.Sessions(c).CompleteAsync(db.UserB,id,PaymentMethod.Cash);return true;}catch(ValidationException){return false;}});
        await Task.WhenAll(cancel,complete);
        await using(var c=db.Context()) {
            var saved=await c.ServiceSessions.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==id);
            if(saved==null){Assert.True(cancel.Result);Assert.False(complete.Result);Assert.False(await c.Payments.AnyAsync(p=>p.ServiceSessionId==id));Assert.False(await c.Invoices.AnyAsync(i=>i.ServiceSessionId==id));}
            else {Assert.Equal(ServiceSessionStatus.Completed,saved.Status);Assert.True(complete.Result);Assert.False(cancel.Result);Assert.Equal(1,await c.Invoices.CountAsync(i=>i.ServiceSessionId==id));Assert.Equal(100m,await c.Payments.Where(p=>p.ServiceSessionId==id).SumAsync(p=>p.Amount));}
        }
    }

    [SqlFact]
    public async Task Real_cancel_rolls_back_every_child_when_session_delete_fails()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();Guid id;
        await using(var c=db.Context()) {
            await db.Sessions(c).StartAsync(db.UserA,null);id=(await db.Sessions(c).GetDashboardAsync(db.UserA))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Beard,1,0);
            c.Payments.Add(new(){ServiceSessionId=id,Amount=10m,Method=PaymentMethod.Cash});await c.SaveChangesAsync();
            await c.Database.ExecuteSqlRawAsync("CREATE TRIGGER AuditRejectSessionDelete ON ServiceSessions AFTER DELETE AS BEGIN THROW 51000, 'isolated rollback test', 1; END;");
        }
        await using(var c=db.Context())await Assert.ThrowsAsync<DbUpdateException>(()=>db.Sessions(c).CancelAsync(db.UserA,id));
        await using(var c=db.Context()) {
            Assert.True(await c.ServiceSessions.AnyAsync(s=>s.Id==id));Assert.Equal(1,await c.ServiceSessionItems.CountAsync(i=>i.ServiceSessionId==id));Assert.Equal(10m,await c.Payments.Where(p=>p.ServiceSessionId==id).SumAsync(p=>p.Amount));
            Assert.False(await c.Invoices.AnyAsync());await c.Database.ExecuteSqlRawAsync("DROP TRIGGER AuditRejectSessionDelete;");
        }
    }

    [SqlFact]
    public async Task Real_daily_monthly_yearly_midnight_asof_and_empty_periods_reconcile()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();db.Clock.Now=Utc(2027,1,2,12);
        await using(var c=db.Context()) {
            var first=Closed(db,db.EmployeeA,135m,128.57m,6.43m,Utc(2026,1,31,20,30));first.StartedAt=Utc(2026,1,31,19,30);
            first.Items.Add(new(){ServiceId=db.Haircut,Quantity=1,Amount=33.33m});first.Items.Add(new(){ServiceId=db.Beard,Quantity=1,Amount=95.24m});
            first.Payments.Add(new(){Amount=50m,Method=PaymentMethod.Cash,PaidAt=Utc(2026,1,31,19,45)});first.Payments.Add(new(){Amount=85m,Method=PaymentMethod.Card,PaidAt=first.CompletedAt!.Value});
            var last=Closed(db,db.EmployeeB,100m,95.24m,4.76m,Utc(2026,12,31,20,0));last.StartedAt=Utc(2026,12,31,19,50);last.Items.Add(new(){ServiceId=db.Beard,Quantity=1,Amount=95.24m});last.Payments.Add(new(){Amount=100m,Method=PaymentMethod.Card,PaidAt=last.CompletedAt!.Value});
            c.ServiceSessions.AddRange(first,last);await c.SaveChangesAsync();
        }
        await using(var c=db.Context()) {
            var service=db.Reports(c);
            var january=await service.GetReportAsync(new(){Type=ReportType.Monthly,Year=2026,Month=1});Assert.Equal(0m,january.Totals.GrossRevenue);Assert.Equal(50m,january.Totals.Cash);Assert.Equal(1,january.BusyHours.Single().TransactionCount);
            var day=await service.GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,31)});Assert.Equal(50m,day.Totals.Cash);Assert.Equal(0m,day.Totals.GrossRevenue);Assert.Equal(23,day.BusyHours.Single().Hour);
            day=await service.GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,2,1)});Assert.Equal(135m,day.Totals.GrossRevenue);Assert.Equal(85m,day.Totals.Card);Assert.Equal(0m,day.Totals.Cash);
            var year=await service.GetReportAsync(new(){Type=ReportType.Yearly,Year=2026});Assert.Equal(135m,year.Totals.GrossRevenue);Assert.Equal(128.57m,year.Totals.NetRevenue);Assert.Equal(6.43m,year.Totals.Tax);Assert.Equal(2,year.BusyHours.Single().TransactionCount);
            var next=await service.GetReportAsync(new(){Type=ReportType.Yearly,Year=2027});Assert.Equal(100m,next.Totals.GrossRevenue);Assert.Equal(100m,next.Totals.Card);
            var empty=await service.GetReportAsync(new(){Type=ReportType.Monthly,Year=2026,Month=3});Assert.Equal(0m,empty.Totals.GrossRevenue);Assert.Empty(empty.Employees);Assert.Empty(empty.TopServices);
            db.Clock.Now=Utc(2026,1,31,20,45);var partial=await service.GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,2,1)});Assert.True(partial.IsPartial);Assert.Single(partial.Buckets);Assert.Equal(135m,partial.Totals.GrossRevenue);
            db.Clock.Now=Utc(2026,1,31,20,15);var beforeCompletion=await service.GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,31)});Assert.Equal(0m,beforeCompletion.Totals.Cash);
        }
    }

    [SqlFact]
    public async Task Real_price_changes_inactive_catalog_and_name_guards_preserve_history()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();Guid id;
        await using(var c=db.Context()) {
            await db.Sessions(c).StartAsync(db.UserA,null);id=(await db.Sessions(c).GetDashboardAsync(db.UserA))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Beard,1,0);await db.Sessions(c).CompleteAsync(db.UserA,id,PaymentMethod.Cash);
        }
        await using(var c=db.Context()) {
            var service=new ServiceService(new ServiceRepository(c),new ServiceCategoryRepository(c));
            await service.UpdateAsync(db.Beard,new(){NameEn="Beard",NameAr="",Price=999m,ServiceCategoryId=db.CategoryId,IsActive=false});
            await Assert.ThrowsAsync<ValidationException>(()=>service.UpdateAsync(db.Beard,new(){NameEn="Renamed",Price=999m,ServiceCategoryId=db.CategoryId}));
        }
        await using(var c=db.Context()) {
            using var manager=db.Users(c);
            var failedRename=await new EmployeeService(new EmployeeRepository(c),manager,c).UpdateAsync(db.EmployeeA,new(){Name="Changed Alice",UserName="must-not-change"});
            Assert.False(failedRename.Succeeded);Assert.Equal("audit-a",(await c.Users.AsNoTracking().SingleAsync(u=>u.Id==db.UserA)).UserName);
            var employee=await c.Employees.SingleAsync(e=>e.Id==db.EmployeeA);employee.IsActive=false;await c.SaveChangesAsync();
            Assert.True(await new EmployeeRepository(c).HasHistoryAsync(db.EmployeeA));
            var invoice=await new InvoiceService(new InvoiceRepository(c)).GetCompletedBySessionIdAsync(id,null);
            Assert.Equal("Beard",invoice!.Items.Single().NameEn);Assert.Equal(100m,invoice.Items.Single().PriceIncludingVat);Assert.Equal(100m,invoice.TotalAmount);
            Assert.Equal(100m,(await new InvoiceRepository(c).GetDashboardSummaryAsync()).GrossRevenue);
            Assert.True(await new ServiceService(new ServiceRepository(c),new ServiceCategoryRepository(c)).HardDeleteAsync(db.Beard));
            Assert.True(await c.Services.AsNoTracking().AnyAsync(s=>s.Id==db.Beard && !s.IsActive));
            Assert.False(await db.Sessions(c).CancelAsync(db.UserA,id));
        }
    }

    [SqlFact]
    public async Task Real_overpayment_and_reductions_below_paid_amount_do_not_commit()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();Guid id;
        await using(var c=db.Context()){await db.Sessions(c).StartAsync(db.UserA,null);id=(await db.Sessions(c).GetDashboardAsync(db.UserA))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Beard,1,0);c.Payments.Add(new(){ServiceSessionId=id,Amount=80m,Method=PaymentMethod.Cash});await c.SaveChangesAsync();}
        await using(var c=db.Context())await Assert.ThrowsAsync<ValidationException>(()=>db.Sessions(c).RemoveItemAsync(db.UserA,id,db.Beard));
        await using(var c=db.Context()){Assert.Equal(1,await c.ServiceSessionItems.CountAsync());c.Payments.Add(new(){ServiceSessionId=id,Amount=30m,Method=PaymentMethod.Card});await c.SaveChangesAsync();}
        await using(var c=db.Context())await Assert.ThrowsAsync<ValidationException>(()=>db.Sessions(c).CompleteAsync(db.UserA,id,PaymentMethod.Cash));
        await using(var c=db.Context()){Assert.Equal(ServiceSessionStatus.Open,(await c.ServiceSessions.SingleAsync()).Status);Assert.False(await c.Invoices.AnyAsync());Assert.Equal(110m,await c.Payments.SumAsync(p=>p.Amount));Assert.True(await db.Sessions(c).CancelAsync(db.UserA,id));Assert.False(await c.Payments.AnyAsync());}
    }

    [SqlFact]
    public async Task Real_different_barbers_complete_with_unique_invoice_numbers()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();
        var ids=new List<(Guid User,Guid Session)>();
        foreach(var user in new[]{db.UserA,db.UserB}){await using var c=db.Context();await db.Sessions(c).StartAsync(user,null);var id=(await db.Sessions(c).GetDashboardAsync(user))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(user,id,db.Beard,1,0);ids.Add((user,id));}
        await Task.WhenAll(ids.Select(async item=>{await using var c=db.Context();await db.Sessions(c).CompleteAsync(item.User,item.Session,PaymentMethod.Cash);}));
        await using(var c=db.Context()){Assert.Equal(2,await c.Invoices.CountAsync());Assert.Equal(2,await c.Invoices.Select(i=>i.InvoiceNumber).Distinct().CountAsync());Assert.Equal(200m,await c.Payments.SumAsync(p=>p.Amount));}
    }

    [SqlFact]
    public async Task Real_report_during_completion_sees_one_consistent_dataset()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();Guid id;
        await using(var c=db.Context()){await db.Sessions(c).StartAsync(db.UserA,null);id=(await db.Sessions(c).GetDashboardAsync(db.UserA))!.Session!.Id;await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Haircut,1,0);await db.Sessions(c).ChangeQuantityAsync(db.UserA,id,db.Beard,1,0);c.Payments.Add(new(){ServiceSessionId=id,Amount=50m,Method=PaymentMethod.Cash,PaidAt=db.Clock.Now.AddMinutes(-1)});await c.SaveChangesAsync();}
        var complete=Task.Run(async()=>{await using var c=db.Context();await db.Sessions(c).CompleteAsync(db.UserA,id,PaymentMethod.Card);});
        var read=Task.Run(async()=>{await using var c=db.Context();var clock=new AuditClock{Now=db.Clock.Now.AddHours(1)};return await new ReportService(new ReportRepository(c),clock).GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,16)});});
        await Task.WhenAll(complete,read);var report=read.Result;
        Assert.Contains(report.Totals.GrossRevenue,new[]{0m,135m});Assert.Equal(report.Totals.GrossRevenue,report.CollectedAmount);
        Assert.Equal(report.Totals.GrossRevenue==0m?0:1,report.Totals.InvoiceCount);
    }

    [SqlFact]
    public async Task Real_zero_amounts_and_completed_without_invoice_do_not_divide_by_zero()
    {
        await using var db=new SqlAuditDatabase();await db.InitializeAsync();
        await using(var c=db.Context()){
            c.ServiceSessions.Add(new(){EmployeeId=db.EmployeeA,Status=ServiceSessionStatus.Completed,StartedAt=Utc(2026,1,15,9),CompletedAt=Utc(2026,1,15,10),TaxRate=0m});
            c.ServiceSessions.Add(Closed(db,db.EmployeeB,0m,0m,0m,Utc(2026,1,15,11)));await c.SaveChangesAsync();
        }
        await using(var c=db.Context()){
            var report=await db.Reports(c).GetReportAsync(new(){Type=ReportType.Daily,Date=new(2026,1,15)});
            Assert.Equal(0m,report.Totals.GrossRevenue);Assert.Equal(1,report.Totals.InvoiceCount);Assert.Equal(0m,report.CollectedAmount);
            Assert.Equal(2,report.Employees.Count);Assert.All(report.Employees,e=>Assert.Equal(0m,e.AverageInvoiceAmount));Assert.Empty(report.MostServicesEmployees);
        }
    }
}
