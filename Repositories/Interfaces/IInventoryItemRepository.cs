using ChurchPortal.Core.Entities;

namespace ChurchPortal.Repositories.Interfaces
{
    public interface IInventoryItemRepository : IBaseRepository<InventoryItem>
    {
        /// <summary>Untracked, not deleted, with sub-category and category loaded.</summary>
        Task<List<InventoryItem>> GetAllWithCategoriesAsync();
    }
}
