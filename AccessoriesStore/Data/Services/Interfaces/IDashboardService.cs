using AccessoriesStore.ViewModels.Admin;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardViewModel> GetDashboardAsync();
    }
}