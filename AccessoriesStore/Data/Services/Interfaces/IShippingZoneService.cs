using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IShippingZoneService
    {
        Task<List<ShippingZone>> GetAllAsync();
        Task<ShippingZone> GetByIdAsync(int id);
        Task AddAsync(ShippingZone zone);
        Task UpdateAsync(ShippingZone zone);
        Task DeleteAsync(int id);

    }
}
