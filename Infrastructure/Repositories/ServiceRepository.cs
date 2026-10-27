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
                    NameEn = service.NameEn,
                    CategoryName = service.ServiceCategory.NameEn,
                    Price = service.Price,
                    IsActive = service.IsActive
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceEditDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Services.AsNoTracking()
                .Where(service => service.Id == id)
                .Select(service => new ServiceEditDto
                {
                    NameEn = service.NameEn,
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

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
