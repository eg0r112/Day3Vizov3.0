using FastFood.Core.Models;

namespace FastFood.Core.Interfaces
{
    public interface ICustomerRepository
    {
        Task<Customer?> GetByIdAsync(int id);
        Task UpdateAsync(Customer customer);
    }
}
