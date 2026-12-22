using Application.DTOs.Services;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class ServiceRepository : IServiceRepository
    {
        private readonly AppDbContext _context;

        public ServiceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Services.AsNoTracking()
                .OrderBy(service => service.NameEn)
                .ThenBy(service => service.Id)
                .Select(service => new ServiceListDto
                {
                    Id = service.Id,
                    CategoryId = service.ServiceCategoryId,
                    CategoryIsActive = service.ServiceCategory.IsActive,
                    NameEn = service.NameEn,
                    NameAr = service.NameAr,
                    CategoryName = service.ServiceCategory.NameEn,
                    CategoryNameAr = service.ServiceCategory.NameAr,
                    Price = service.Price,
                    IsActive = service.IsActive
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ServiceSalesDto>> GetSoldQuantitiesAsync(DateTime startsAtUtc, DateTime endsAtUtc, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessionItems.AsNoTracking()
                .Where(item => item.ServiceSession.Status == Domain.Enums.ServiceSessionStatus.Completed
                    && item.ServiceSession.CompletedAt >= startsAtUtc && item.ServiceSession.CompletedAt < endsAtUtc)
                .GroupBy(item => item.ServiceId)
                .Select(group => new ServiceSalesDto
                {
                    ServiceId = group.Key,
                    Quantity = group.Sum(item => item.Quantity)
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Services.AsNoTracking()
                .Where(service => service.Id == id && service.IsActive && service.ServiceCategory.IsActive)
                .Select(service => new ServiceEditDto
                {
                    NameEn = service.NameEn,
                    NameAr = service.NameAr,
                    ServiceCategoryId = service.ServiceCategoryId,
                    Price = service.Price,
                    IsActive = service.IsActive
                })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<Service?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Services.SingleOrDefaultAsync(service => service.Id == id, cancellationToken);
        }

        public async Task AddAsync(Service service, CancellationToken cancellationToken = default)
        {
            await _context.Services.AddAsync(service, cancellationToken);
        }

        public async Task<bool> IsInUseAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessionItems.AsNoTracking()
                .AnyAsync(item => item.ServiceId == id, cancellationToken);
        }

        public void Remove(Service service) { _context.Services.Remove(service); }
        public async Task<bool> HasHistoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ServiceSessionItems.AsNoTracking().AnyAsync(item => item.ServiceId == id
                && (item.ServiceSession.Status != Domain.Enums.ServiceSessionStatus.Open || item.ServiceSession.Invoice != null), cancellationToken);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
