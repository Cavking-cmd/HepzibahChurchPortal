using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Repositories.Implementattions
{
    public class InventoryCategoryRepository : BaseRepository<InventoryCategory>, IInventoryCategoryRepository
    {
        public InventoryCategoryRepository(ChurchPortalDbContext context) : base(context)
        {
        }

        public async Task<List<InventoryCategory>> GetTreeAsync(bool activeOnly)
        {
            var categories = await _context.InventoryCategories
                .AsNoTracking()
                .Include(c => c.SubCategories)
                .Where(c => !c.IsDeleted && (!activeOnly || c.IsActive))
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .ToListAsync();

            foreach (var category in categories)
            {
                category.SubCategories = category.SubCategories
                    .Where(s => !s.IsDeleted && (!activeOnly || s.IsActive))
                    .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
                    .ToList();
            }

            return categories;
        }

        public Task<Dictionary<Guid, int>> GetItemCountsAsync()
        {
            return _context.InventoryItems
                .AsNoTracking()
                .Where(i => !i.IsDeleted && i.SubCategoryId != null)
                .GroupBy(i => i.SubCategoryId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
        }

        public Task<InventorySubCategory?> GetSubCategoryAsync(Guid id)
        {
            return _context.InventorySubCategories
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);
        }

        public Task<bool> CategoryNameTakenAsync(string normalizedName, Guid? exceptId)
        {
            return _context.InventoryCategories.AnyAsync(c =>
                !c.IsDeleted && c.NormalizedName == normalizedName && (exceptId == null || c.Id != exceptId));
        }

        public Task<bool> SubCategoryNameTakenAsync(Guid categoryId, string normalizedName, Guid? exceptId)
        {
            return _context.InventorySubCategories.AnyAsync(s =>
                !s.IsDeleted && s.CategoryId == categoryId && s.NormalizedName == normalizedName && (exceptId == null || s.Id != exceptId));
        }

        public Task<bool> AnyCategoriesAsync()
        {
            return _context.InventoryCategories.AnyAsync();
        }

        public void AddSubCategory(InventorySubCategory subCategory)
        {
            _context.InventorySubCategories.Add(subCategory);
        }

        public Task<List<InventoryItem>> GetItemsAsync(IReadOnlyCollection<Guid> ids)
        {
            return _context.InventoryItems
                .Where(i => ids.Contains(i.Id) && !i.IsDeleted)
                .ToListAsync();
        }

        public Task SyncSerialsAsync(InventoryItem item) => InventorySerials.SyncAsync(_context, item);

        public Task MoveUnitsAsync(InventoryItem from, InventoryItem to) => InventorySerials.MoveUnitsAsync(_context, from, to);

        public Task<int> RetagGroupAsync(Guid? categoryId, Guid? subCategoryId) =>
            InventoryTagger.RetagGroupAsync(_context, categoryId, subCategoryId);

        public Task<List<string>> CategoryCodesAsync(Guid? exceptId) =>
            _context.InventoryCategories
                .Where(c => c.Code != null && (exceptId == null || c.Id != exceptId))
                .Select(c => c.Code!)
                .ToListAsync();

        public Task<List<string>> SubCategoryCodesAsync(Guid categoryId, Guid? exceptId) =>
            _context.InventorySubCategories
                .Where(s => s.CategoryId == categoryId && s.Code != null && (exceptId == null || s.Id != exceptId))
                .Select(s => s.Code!)
                .ToListAsync();

        public Task<int> SyncItemCategoryNameAsync(Guid categoryId, string name)
        {
            return _context.InventoryItems
                .Where(i => i.SubCategory != null && i.SubCategory.CategoryId == categoryId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(i => i.Category, name));
        }
    }
}
