using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using ChurchPortal.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Repositories.Implementattions
{
    public class InventoryItemRepository : BaseRepository<InventoryItem>, IInventoryItemRepository
    {
        public InventoryItemRepository(ChurchPortalDbContext context) : base(context)
        {
        }

        public Task<List<InventoryItem>> GetAllWithCategoriesAsync()
        {
            return _context.InventoryItems
                .AsNoTracking()
                .Include(i => i.SubCategory!)
                .ThenInclude(s => s.Category)
                .Where(i => !i.IsDeleted)
                .ToListAsync();
        }
    }
}
