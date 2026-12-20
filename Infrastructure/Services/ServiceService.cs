using Application.DTOs.Services;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Services
{
    public class ServiceService : IServiceService
    {
        private readonly IServiceRepository _serviceRepository;
        private readonly IServiceCategoryRepository _categoryRepository;
        private readonly TimeProvider _timeProvider;

        public ServiceService(IServiceRepository serviceRepository, IServiceCategoryRepository categoryRepository, TimeProvider? timeProvider = null)
        {
            _serviceRepository = serviceRepository;
            _categoryRepository = categoryRepository;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _serviceRepository.GetAllAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ServiceSalesDto>> GetMonthlySalesAsync(CancellationToken cancellationToken = default)
        {
            // Ay sınırları Abu Dabi (UTC+4) takvimine göredir.
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var local = nowUtc.AddHours(4);
            var monthStartUtc = DateTime.SpecifyKind(new DateTime(local.Year, local.Month, 1).AddHours(-4), DateTimeKind.Utc);
            return await _serviceRepository.GetSoldQuantitiesAsync(monthStartUtc, nowUtc, cancellationToken);
        }

        public async Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _serviceRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<Guid> CreateAsync(ServiceEditDto dto, CancellationToken cancellationToken = default)
        {
            await ValidateAsync(dto, cancellationToken);
            var service = new Service
            {
                Id = Guid.NewGuid(),
                NameEn = dto.NameEn.Trim(),
                NameAr = dto.NameAr?.Trim() ?? string.Empty,
                ServiceCategoryId = dto.ServiceCategoryId,
                Price = dto.Price,
                IsActive = dto.IsActive
            };
            await _serviceRepository.AddAsync(service, cancellationToken);
            await _serviceRepository.SaveChangesAsync(cancellationToken);
            return service.Id;
        }

        public async Task<bool> UpdateAsync(Guid id, ServiceEditDto dto, CancellationToken cancellationToken = default)
        {
            var service = await _serviceRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (service == null)
                return false;

            await ValidateAsync(dto, cancellationToken);
            if ((service.NameEn != dto.NameEn.Trim() || service.NameAr != (dto.NameAr?.Trim() ?? string.Empty))
                && await _serviceRepository.HasHistoryAsync(id, cancellationToken))
                throw new ValidationException("This service has historical transactions. Its names cannot be changed; create a new service instead.");
            service.NameEn = dto.NameEn.Trim();
            service.NameAr = dto.NameAr?.Trim() ?? string.Empty;
            service.ServiceCategoryId = dto.ServiceCategoryId;
            service.Price = dto.Price;
            service.IsActive = dto.IsActive;
            service.UpdatedAt = DateTime.UtcNow;
            await _serviceRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var service = await _serviceRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (service == null)
                return false;

            service.IsActive = false;
            service.UpdatedAt = DateTime.UtcNow;
            await _serviceRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> HardDeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var service = await _serviceRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (service == null) return false;
            if (await _serviceRepository.IsInUseAsync(id, cancellationToken))
                throw new ValidationException("This service is used in a session and cannot be permanently deleted. Deactivate it instead.");
            _serviceRepository.Remove(service);
            await _serviceRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task ValidateAsync(ServiceEditDto dto, CancellationToken cancellationToken)
        {
            Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
            if (dto.Price != decimal.Round(dto.Price, 2))
                throw new ValidationException("Price must have at most two decimal places.");
            if (dto.ServiceCategoryId == Guid.Empty
                || await _categoryRepository.GetByIdAsync(dto.ServiceCategoryId, cancellationToken) == null)
                throw new ValidationException("Please select an existing category.");
        }
    }
}
