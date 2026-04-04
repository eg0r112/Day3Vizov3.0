using FastFood.Core.Models;

namespace FastFood.Core.Interfaces
{
    public interface IMenuItemRepository
    {
        Task<MenuItem?> GetByIdAsync(int id);
        Task<List<MenuItem>> GetByIdsAsync(List<int> ids);
    }
}
