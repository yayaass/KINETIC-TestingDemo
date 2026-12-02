using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class ShippingZoneService : IShippingZoneService
    {
        private readonly AppDbContext _context;

        public ShippingZoneService(AppDbContext context)
        {
            _context = context;

        }

        public async Task<List<ShippingZone>> GetAllAsync()
        {
            var data = await _context.ShippingZones
                .OrderBy(z => z.Governorate)
               .ToListAsync();

            return data;
        }

        public async Task<ShippingZone> GetByIdAsync(int id)
        {
            var zone = await _context.ShippingZones.FindAsync(id);
            return zone;
        }

        public async Task AddAsync(ShippingZone zone)
        {
            await _context.ShippingZones.AddAsync(zone);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ShippingZone zone)
        {
            _context.ShippingZones.Update(zone);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var zone = await _context.ShippingZones.FindAsync(id);

            if (zone != null)
            {
                _context.ShippingZones.Remove(zone);
                await _context.SaveChangesAsync();
            }
        }
    }
}