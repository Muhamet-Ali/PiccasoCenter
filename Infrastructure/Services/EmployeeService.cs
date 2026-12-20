using Application.DTOs.Employees;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly AppDbContext _context;
        private readonly TimeProvider _timeProvider;

        public EmployeeService(IEmployeeRepository employeeRepository, UserManager<AppUser> userManager, AppDbContext context, TimeProvider? timeProvider = null)
        {
            _employeeRepository = employeeRepository;
            _userManager = userManager;
            _context = context;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<EmployeeEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _employeeRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<EmployeeDetailDto?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _employeeRepository.GetDetailsByIdAsync(id, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        public async Task<IdentityResult> CreateAsync(EmployeeEditDto dto, CancellationToken cancellationToken = default)
        {
            var validation = Validate(dto, requirePassword: true);
            if (!validation.Succeeded)
                return validation;

            // Identity hesabı ve çalışan kaydı birlikte kaydedilir.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = dto.UserName.Trim(),
                IsActive = true
            };
            var result = await _userManager.CreateAsync(user, dto.Password!);
            if (!result.Succeeded)
                return result;

            result = await _userManager.AddToRoleAsync(user, "Berber");
            if (!result.Succeeded)
                return result;

            await _employeeRepository.AddAsync(new Employee
            {
                Id = Guid.NewGuid(),
                AppUserId = user.Id,
                Name = dto.Name.Trim(),
                IsActive = true
            }, cancellationToken);
            await _employeeRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> UpdateAsync(Guid id, EmployeeEditDto dto, CancellationToken cancellationToken = default)
        {
            var validation = Validate(dto, requirePassword: false);
            if (!validation.Succeeded)
                return validation;

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var employee = await _employeeRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (employee == null)
                return Failure("Barber not found.");

            var user = await _userManager.FindByIdAsync(employee.AppUserId.ToString());
            if (user == null || !await _userManager.IsInRoleAsync(user, "Berber")
                || await _userManager.IsInRoleAsync(user, "Admin"))
                return Failure("The linked account cannot be updated as a barber.");

            if (employee.Name != dto.Name.Trim() && await _employeeRepository.HasHistoryAsync(id, cancellationToken))
                return Failure("This barber has historical transactions. The name cannot be changed.");
            var result = await _userManager.SetUserNameAsync(user, dto.UserName.Trim());
            if (!result.Succeeded)
                return result;

            if (!string.IsNullOrEmpty(dto.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                result = await _userManager.ResetPasswordAsync(user, token, dto.Password);
                if (!result.Succeeded)
                    return result;
            }

            employee.Name = dto.Name.Trim();
            employee.UpdatedAt = DateTime.UtcNow;
            await _employeeRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var employee = await _employeeRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (employee == null)
                return Failure("Barber not found.");

            var user = await _userManager.FindByIdAsync(employee.AppUserId.ToString());
            if (user == null || !await _userManager.IsInRoleAsync(user, "Berber")
                || await _userManager.IsInRoleAsync(user, "Admin"))
                return Failure("The linked account cannot be deleted as a barber.");

            // Geçmiş faturalar korunur; giriş hesabı ve çalışan birlikte pasife alınır.
            user.IsActive = false;
            var result = await _userManager.UpdateSecurityStampAsync(user);
            if (!result.Succeeded)
                return result;

            employee.IsActive = false;
            employee.UpdatedAt = DateTime.UtcNow;
            await _employeeRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return IdentityResult.Success;
        }

        private static IdentityResult Validate(EmployeeEditDto dto, bool requirePassword)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length > 200)
                return Failure("Name is required and must not exceed 200 characters.");
            if (string.IsNullOrWhiteSpace(dto.UserName) || dto.UserName.Trim().Length > 256)
                return Failure("Username is required and must not exceed 256 characters.");
            if (requirePassword && string.IsNullOrEmpty(dto.Password))
                return Failure("Password is required.");
            return IdentityResult.Success;
        }

        private static IdentityResult Failure(string description)
        {
            return IdentityResult.Failed(new IdentityError { Description = description });
        }

        public async Task<IReadOnlyList<EmployeeListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _employeeRepository.GetAllAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<EmployeeActivityDto>> GetMonthlyActivityAsync(CancellationToken cancellationToken = default)
        {
            // Ay sınırları Abu Dabi (UTC+4) takvimine göredir.
            var local = _timeProvider.GetUtcNow().UtcDateTime.AddHours(4);
            var monthStartUtc = DateTime.SpecifyKind(new DateTime(local.Year, local.Month, 1).AddHours(-4), DateTimeKind.Utc);
            return await _employeeRepository.GetActivityAsync(monthStartUtc, monthStartUtc.AddMonths(1), cancellationToken);
        }
    }
}
