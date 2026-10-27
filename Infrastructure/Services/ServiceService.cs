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

        public ServiceService(IServiceRepository serviceRepository, IServiceCategoryRepository categoryRepository)
        {
            _serviceRepository = serviceRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _serviceRepository.GetAllAsync(cancellationToken);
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
                NameAr = string.Empty,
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
            service.NameEn = dto.NameEn.Trim();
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
