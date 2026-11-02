using Domain.Entities;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc;
using PicassoSystem;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured.");

    options.UseSqlServer(connectionString);
});

builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 10;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Home/Index";
    options.AccessDeniedPath = "/Home/Index";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("Login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        var message = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>()["Too many attempts. Please try again later."].Value;
        await context.HttpContext.Response.WriteAsync(message, cancellationToken);
    };
});

// Add services to the container.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("en");
    options.AddSupportedCultures("en", "ar-AE");
    options.AddSupportedUICultures("en", "ar-AE");
    options.RequestCultureProviders = new List<IRequestCultureProvider> { new CookieRequestCultureProvider() };
});
builder.Services.AddControllersWithViews().AddDataAnnotationsLocalization(options =>
    options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(typeof(SharedResource)));
builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizer<SharedResource>>((options, text) =>
{
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, field) => text["The value '{0}' is not valid for {1}.", value, text[field]]);
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field => text["The field {0} must be a number.", text[field]]);
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(value => text["A value is required."]);
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(value => text["The value '{0}' is invalid.", value]);
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(field => text["The {0} field is required.", text[field]]);
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() => text["A value is required."]);
    options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(field => text["The value is not valid for {0}.", text[field]]);
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(value => text["The value '{0}' is invalid.", value]);
    options.ModelBindingMessageProvider.SetNonPropertyUnknownValueIsInvalidAccessor(() => text["A value is required."]);
    options.ModelBindingMessageProvider.SetNonPropertyValueMustBeANumberAccessor(() => text["Please enter a valid number."]);
});
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IServiceSessionRepository, ServiceSessionRepository>();
builder.Services.AddScoped<IServiceSessionService, ServiceSessionService>();
builder.Services.AddSingleton<IInvoiceTaxRateService, InvoiceTaxRateService>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IServiceCategoryRepository, ServiceCategoryRepository>();
builder.Services.AddScoped<IServiceCategoryService, ServiceCategoryService>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IAppointmentManagementService, AppointmentManagementService>();

var app = builder.Build();

//Role yoksa oluştur, 
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    string[] roleNames = { "Admin", "Berber" };

    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var result = await roleManager.CreateAsync(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = roleName
            });

            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Required role '{roleName}' could not be created.");
            }
        }
    }

    // Kullanci yoksa berber  veya admin oluştur
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

    foreach (var roleName in roleNames)
    {
        var accountSection = builder.Configuration.GetSection($"DefaultUsers:{roleName}");
        var email = roleName == "Admin" ? accountSection["Email"]?.Trim() : null;
        var userName = roleName == "Admin" ? email : accountSection["UserName"]?.Trim();
        var password = accountSection["Password"];

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"DefaultUsers:{roleName} credentials must be configured.");
        }

        if (roleName == "Admin" && !System.Net.Mail.MailAddress.TryCreate(email, out _))
        {
            throw new InvalidOperationException("DefaultUsers:Admin:Email must be a valid email address.");
        }

        var user = roleName == "Admin"
            ? await userManager.FindByEmailAsync(email!)
            : await userManager.FindByNameAsync(userName);

        if (user == null)
        {
            user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = email,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errorCodes = string.Join(", ", createResult.Errors.Select(error => error.Code));
                throw new InvalidOperationException($"Default {roleName} user could not be created: {errorCodes}.");
            }
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"Default {roleName} user could not be assigned its role.");
            }
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRequestLocalization();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
