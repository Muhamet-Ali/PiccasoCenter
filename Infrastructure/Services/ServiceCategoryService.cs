using Application.DTOs.ServiceCategories;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Services
{
    public class ServiceCategoryService : IServiceCategoryService
    {
        private readonly IServiceCategoryRepository _categoryRepository;

        public ServiceCategoryService(IServiceCategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<IReadOnlyList<ServiceCategoryListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _categoryRepository.GetAllAsync(cancellationToken);
        }

        public async Task<ServiceCategoryEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _categoryRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<Guid> CreateAsync(ServiceCategoryEditDto dto, CancellationToken cancellationToken = default)
        {
            Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
            var category = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                NameEn = dto.NameEn.Trim(),
                NameAr = dto.NameAr?.Trim() ?? string.Empty,
                IsActive = dto.IsActive
            };
            await _categoryRepository.AddAsync(category, cancellationToken);
            await _categoryRepository.SaveChangesAsync(cancellationToken);
            return category.Id;
        }

        public async Task<bool> UpdateAsync(Guid id, ServiceCategoryEditDto dto, CancellationToken cancellationToken = default)
        {
            Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
            var category = await _categoryRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (category == null)
                return false;

            category.NameEn = dto.NameEn.Trim();
            category.NameAr = dto.NameAr?.Trim() ?? string.Empty;
            category.IsActive = dto.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            await _categoryRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> HardDeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var category = await _categoryRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (category == null) return false;
            if (await _categoryRepository.HasServicesAsync(id, cancellationToken))
                throw new ValidationException("This category contains services. Move or permanently delete those services first.");
            _categoryRepository.Remove(category);
            await _categoryRepository.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var category = await _categoryRepository.GetTrackedByIdAsync(id, cancellationToken);
            if (category == null)
                return false;

            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;
            await _categoryRepository.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
