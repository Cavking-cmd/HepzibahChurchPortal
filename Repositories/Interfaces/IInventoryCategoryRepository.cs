using ChurchPortal.Core.Entities;

namespace ChurchPortal.Repositories.Interfaces
{
    public interface IInventoryCategoryRepository : IBaseRepository<InventoryCategory>
    {
        /// <summary>Untracked categories with their sub-categories, ordered for display.</summary>
        Task<List<InventoryCategory>> GetTreeAsync(bool activeOnly);

        /// <summary>Number of (not deleted) inventory records in each sub-category.</summary>
        Task<Dictionary<Guid, int>> GetItemCountsAsync();

        Task<InventorySubCategory?> GetSubCategoryAsync(Guid id);
        Task<bool> CategoryNameTakenAsync(string normalizedName, Guid? exceptId);
        Task<bool> SubCategoryNameTakenAsync(Guid categoryId, string normalizedName, Guid? exceptId);
        Task<bool> AnyCategoriesAsync();
        void AddSubCategory(InventorySubCategory subCategory);

        /// <summary>Tracked inventory records with the given ids.</summary>
        Task<List<InventoryItem>> GetItemsAsync(IReadOnlyCollection<Guid> ids);

        /// <summary>Next free asset tag in this sub-category (gives it and its category a code if missing).</summary>
        Task<string> NextAssetTagAsync(InventorySubCategory sub);

        /// <summary>Rewrites tags in a category or sub-category after its code changed; numbers are kept.</summary>
        Task<int> RetagGroupAsync(Guid? categoryId, Guid? subCategoryId);

        /// <summary>Codes in use: every category code, or the sub-category codes within one category.</summary>
        Task<List<string>> CategoryCodesAsync(Guid? exceptId);
        Task<List<string>> SubCategoryCodesAsync(Guid categoryId, Guid? exceptId);

        /// <summary>Rewrites the stored category name on every item under this category.</summary>
        Task<int> SyncItemCategoryNameAsync(Guid categoryId, string name);
    }
}
