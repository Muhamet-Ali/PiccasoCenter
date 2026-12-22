using Application.DTOs.ServiceCategories;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class ServiceCategoryRepository : IServiceCategoryRepository
    {
        private readonly AppDbContext _context;

        public ServiceCategoryRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ServiceCategoryListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.ServiceCategories.AsNoTracking()
                .OrderBy(category => category.NameEn)
                .ThenBy(category => category.Id)
                .Select(category => new ServiceCategoryListDto
                {
                    Id = category.Id,
                    NameEn = category.NameEn,
                    NameAr = category.NameAr,
                    IsActive = category.IsActive,
                    ServiceCount = category.Services.Count(service => service.IsActive),
                    MinPrice = category.Services.Where(service => service.IsActive).Min(service => (decimal?)service.Price),
                    MaxPrice = category.Services.Where(service => service.IsActive).Max(service => (decimal?)service.Price),
                    PriceTotal = category.Services.Where(service => service.IsActive).Sum(service => (decimal?)service.Price) ?? 0m
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceCategoryEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceCategories.AsNoTracking()
                .Where(category => category.Id == id && category.IsActive)
                .Select(category => new ServiceCategoryEditDto
                {
                    NameEn = category.NameEn,
                    NameAr = category.NameAr,
                    IsActive = category.IsActive
                })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<ServiceCategory?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceCategories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
        }

        public async Task AddAsync(ServiceCategory category, CancellationToken cancellationToken = default)
        {
            await _context.ServiceCategories.AddAsync(category, cancellationToken);
        }

        public async Task<bool> HasServicesAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Services.AsNoTracking()
                .AnyAsync(service => service.ServiceCategoryId == id, cancellationToken);
        }

        public void Remove(ServiceCategory category) { _context.ServiceCategories.Remove(category); }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
