using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Core.Entities;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChurchPortal.Services.Implementations
{
    /// <summary>
    /// Inventory categories (e.g. Furniture) and sub-categories (e.g. Chairs).
    /// Nothing is hard-deleted: categories and sub-categories are deactivated, which hides
    /// them from the pickers but keeps the items already filed under them.
    /// </summary>
    public class InventoryCategoryService : IInventoryCategoryService
    {
        private const int MaxNameLength = 100;

        private readonly IInventoryCategoryRepository _repository;
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<InventoryCategoryService> _logger;

        public InventoryCategoryService(
            IInventoryCategoryRepository repository,
            IAuditLogRepository auditLogRepository,
            IUnitOfWork unitOfWork,
            ILogger<InventoryCategoryService> logger)
        {
            _repository = repository;
            _auditLogRepository = auditLogRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<BaseResponse<List<InventoryCategoryDto>>> GetTreeAsync(bool includeInactive)
        {
            try
            {
                var categories = await _repository.GetTreeAsync(!includeInactive);
                var counts = await _repository.GetItemCountsAsync();
                var data = categories.Select(c => ToDto(c, counts)).ToList();
                return Ok(data, "Categories found.");
            }
            catch (Exception ex)
            {
                return Unexpected<List<InventoryCategoryDto>>(ex, "load inventory categories");
            }
        }

        public async Task<BaseResponse<InventoryCategoryDto>> CreateCategoryAsync(SaveInventoryCategoryModel model, Guid userId)
        {
            try
            {
                var name = NameNormalizer.Clean(model.Name);
                var error = ValidateName(name, "Category");
                if (error != null) return Fail<InventoryCategoryDto>(error);

                var normalized = NameNormalizer.Normalize(name);
                if (await _repository.CategoryNameTakenAsync(normalized, null))
                {
                    return Fail<InventoryCategoryDto>($"A category called \"{name}\" already exists.");
                }

                var (code, codeError) = PickCode(model.Code, name, true, await _repository.CategoryCodesAsync(null), null);
                if (codeError != null) return Fail<InventoryCategoryDto>(codeError);

                var category = new InventoryCategory
                {
                    Name = name,
                    Code = code,
                    NormalizedName = normalized,
                    Description = Trim(model.Description),
                    IsActive = model.IsActive,
                    SortOrder = model.SortOrder
                };

                await _repository.CreateAsync(category);
                await Audit(nameof(InventoryCategory), category.Id, "Create", userId, name);
                await _unitOfWork.SaveChangesAsync();

                return Ok(ToDto(category, new Dictionary<Guid, int>()), $"Category \"{name}\" added.");
            }
            catch (Exception ex)
            {
                return Unexpected<InventoryCategoryDto>(ex, "add the category");
            }
        }

        public async Task<BaseResponse<InventoryCategoryDto>> UpdateCategoryAsync(Guid id, SaveInventoryCategoryModel model, Guid userId)
        {
            try
            {
                var category = await _repository.GetByIdAsync(id);
                if (category == null) return Fail<InventoryCategoryDto>("Category not found.");

                var name = NameNormalizer.Clean(model.Name);
                var error = ValidateName(name, "Category");
                if (error != null) return Fail<InventoryCategoryDto>(error);

                var normalized = NameNormalizer.Normalize(name);
                if (await _repository.CategoryNameTakenAsync(normalized, id))
                {
                    return Fail<InventoryCategoryDto>($"A category called \"{name}\" already exists.");
                }

                var (code, codeError) = PickCode(model.Code, name, true, await _repository.CategoryCodesAsync(id), category.Code);
                if (codeError != null) return Fail<InventoryCategoryDto>(codeError);
                var codeChanged = code != category.Code;

                var renamed = category.Name != name;
                var before = category.Name;
                category.Name = name;
                category.Code = code;
                category.NormalizedName = normalized;
                category.Description = Trim(model.Description);
                category.IsActive = model.IsActive;
                category.SortOrder = model.SortOrder;
                category.UpdatedDate = DateTime.UtcNow;

                await Audit(nameof(InventoryCategory), category.Id, "Update", userId, renamed ? $"Renamed from \"{before}\" to \"{name}\"." : null);
                await _unitOfWork.SaveChangesAsync();

                if (renamed)
                {
                    // Items store the category name for reports; keep it in step.
                    await _repository.SyncItemCategoryNameAsync(category.Id, name);
                }

                if (codeChanged)
                {
                    // Asset tags carry the category code: HPZ-<this>-CHR-001.
                    await _repository.RetagGroupAsync(category.Id, null);
                    await _unitOfWork.SaveChangesAsync();
                }

                var counts = await _repository.GetItemCountsAsync();
                var tree = await _repository.GetTreeAsync(false);
                var fresh = tree.FirstOrDefault(c => c.Id == id) ?? category;
                return Ok(ToDto(fresh, counts), "Category saved.");
            }
            catch (Exception ex)
            {
                return Unexpected<InventoryCategoryDto>(ex, "save the category");
            }
        }

        public async Task<BaseResponse<InventorySubCategoryDto>> CreateSubCategoryAsync(SaveInventorySubCategoryModel model, Guid userId)
        {
            try
            {
                var category = await _repository.GetByIdAsync(model.CategoryId);
                if (category == null) return Fail<InventorySubCategoryDto>("Choose the category this belongs to.");

                var name = NameNormalizer.Clean(model.Name);
                var error = ValidateName(name, "Sub-category");
                if (error != null) return Fail<InventorySubCategoryDto>(error);

                var normalized = NameNormalizer.Normalize(name);
                if (await _repository.SubCategoryNameTakenAsync(category.Id, normalized, null))
                {
                    return Fail<InventorySubCategoryDto>($"{category.Name} already has a sub-category called \"{name}\".");
                }

                var (code, codeError) = PickCode(model.Code, name, false, await _repository.SubCategoryCodesAsync(category.Id, null), null);
                if (codeError != null) return Fail<InventorySubCategoryDto>(codeError);

                var sub = new InventorySubCategory
                {
                    CategoryId = category.Id,
                    Name = name,
                    Code = code,
                    NormalizedName = normalized,
                    Description = Trim(model.Description),
                    IsActive = model.IsActive,
                    SortOrder = model.SortOrder
                };

                _repository.AddSubCategory(sub);
                await Audit(nameof(InventorySubCategory), sub.Id, "Create", userId, $"{category.Name} → {name}");
                await _unitOfWork.SaveChangesAsync();

                return Ok(ToDto(sub, 0), $"\"{name}\" added under {category.Name}.");
            }
            catch (Exception ex)
            {
                return Unexpected<InventorySubCategoryDto>(ex, "add the sub-category");
            }
        }

        public async Task<BaseResponse<InventorySubCategoryDto>> UpdateSubCategoryAsync(Guid id, SaveInventorySubCategoryModel model, Guid userId)
        {
            try
            {
                var sub = await _repository.GetSubCategoryAsync(id);
                if (sub == null) return Fail<InventorySubCategoryDto>("Sub-category not found.");

                var name = NameNormalizer.Clean(model.Name);
                var error = ValidateName(name, "Sub-category");
                if (error != null) return Fail<InventorySubCategoryDto>(error);

                // Moving a sub-category to another category moves its items with it.
                var targetCategoryId = model.CategoryId == Guid.Empty ? sub.CategoryId : model.CategoryId;
                var target = targetCategoryId == sub.CategoryId ? sub.Category : await _repository.GetByIdAsync(targetCategoryId);
                if (target == null) return Fail<InventorySubCategoryDto>("Category not found.");

                var normalized = NameNormalizer.Normalize(name);
                if (await _repository.SubCategoryNameTakenAsync(target.Id, normalized, id))
                {
                    return Fail<InventorySubCategoryDto>($"{target.Name} already has a sub-category called \"{name}\".");
                }

                var moved = target.Id != sub.CategoryId;
                var takenInTarget = await _repository.SubCategoryCodesAsync(target.Id, id);
                // Keep the current code unless it's asked to change, or it clashes in the category it moves to.
                var keepCode = moved && sub.Code != null && takenInTarget.Contains(sub.Code) ? null : sub.Code;
                var (code, codeError) = PickCode(model.Code, name, false, takenInTarget, keepCode);
                if (codeError != null) return Fail<InventorySubCategoryDto>(codeError);
                var retag = moved || code != sub.Code;

                sub.CategoryId = target.Id;
                sub.Category = target;
                sub.Code = code;
                sub.Name = name;
                sub.NormalizedName = normalized;
                sub.Description = Trim(model.Description);
                sub.IsActive = model.IsActive;
                sub.SortOrder = model.SortOrder;
                sub.UpdatedDate = DateTime.UtcNow;

                await Audit(nameof(InventorySubCategory), sub.Id, "Update", userId, moved ? $"Moved to {target.Name}." : null);
                await _unitOfWork.SaveChangesAsync();

                if (moved)
                {
                    await _repository.SyncItemCategoryNameAsync(target.Id, target.Name);
                }

                if (retag)
                {
                    await _repository.RetagGroupAsync(null, sub.Id);
                    await _unitOfWork.SaveChangesAsync();
                }

                var counts = await _repository.GetItemCountsAsync();
                return Ok(ToDto(sub, counts.TryGetValue(sub.Id, out var c) ? c : 0), "Sub-category saved.");
            }
            catch (Exception ex)
            {
                return Unexpected<InventorySubCategoryDto>(ex, "save the sub-category");
            }
        }

        public async Task<BaseResponse<int>> MoveItemsAsync(MoveInventoryItemsModel model, Guid userId)
        {
            try
            {
                var ids = (model.ItemIds ?? []).Distinct().ToList();
                if (ids.Count == 0) return Fail<int>("Select at least one item.");
                if (ids.Count > 500) return Fail<int>("Move at most 500 items at a time.");

                var sub = await _repository.GetSubCategoryAsync(model.SubCategoryId);
                if (sub == null || sub.Category == null) return Fail<int>("Choose where to move the items.");
                if (!sub.IsActive || !sub.Category.IsActive)
                {
                    return Fail<int>($"{sub.Category.Name} → {sub.Name} is inactive. Reactivate it first.");
                }

                var items = await _repository.GetItemsAsync(ids);
                foreach (var item in items)
                {
                    // A moved item gets a tag in its new group (HPZ-<category>-<sub>-NNN).
                    if (item.SubCategoryId != sub.Id || item.AssetTag == null)
                    {
                        item.SubCategoryId = sub.Id;
                        item.AssetTag = await _repository.NextAssetTagAsync(sub);
                    }

                    item.Category = sub.Category.Name;
                }

                await Audit(nameof(InventorySubCategory), sub.Id, "MoveItems", userId,
                    $"{items.Count} item(s) moved to {sub.Category.Name} → {sub.Name}.");
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<int>
                {
                    Message = $"{items.Count} item{(items.Count == 1 ? "" : "s")} moved to {sub.Category.Name} → {sub.Name}.",
                    Status = true,
                    Data = items.Count
                };
            }
            catch (Exception ex)
            {
                return Unexpected<int>(ex, "move the items");
            }
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// The code to use: the one typed (checked and unique), else the current one, else one made
        /// from the name.
        /// </summary>
        private static (string Code, string? Error) PickCode(string? requested, string name, bool isCategory, List<string> taken, string? current)
        {
            var wanted = InventoryTagger.CleanCode(requested);
            if (wanted == null)
            {
                // Keep the current code unless it clashes (a sub-category moved into a category that already uses it).
                return (current != null && !taken.Contains(current) ? current : InventoryTagger.MakeCode(name, isCategory, taken), null);
            }

            var error = InventoryTagger.CheckCode(wanted);
            if (error != null)
            {
                return (string.Empty, error);
            }

            if (taken.Contains(wanted))
            {
                return (string.Empty, $"The code {wanted} is already used{(isCategory ? " by another category" : " in this category")}. Choose another.");
            }

            return (wanted, null);
        }

        private static string? ValidateName(string name, string what)
        {
            if (name.Length == 0) return $"{what} name is required.";
            if (name.Length > MaxNameLength) return $"{what} name must be {MaxNameLength} characters or fewer.";
            return null;
        }

        private static string? Trim(string? value)
        {
            var cleaned = value?.Trim();
            return string.IsNullOrEmpty(cleaned) ? null : cleaned;
        }

        private static InventoryCategoryDto ToDto(InventoryCategory c, IReadOnlyDictionary<Guid, int> counts) => new()
        {
            Id = c.Id,
            Name = c.Name,
            Code = c.Code,
            Description = c.Description,
            IsActive = c.IsActive,
            SortOrder = c.SortOrder,
            SubCategories = c.SubCategories
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
                .Select(s => ToDto(s, counts.TryGetValue(s.Id, out var n) ? n : 0))
                .ToList()
        };

        private static InventorySubCategoryDto ToDto(InventorySubCategory s, int itemCount) => new()
        {
            Id = s.Id,
            CategoryId = s.CategoryId,
            Name = s.Name,
            Code = s.Code,
            Description = s.Description,
            IsActive = s.IsActive,
            SortOrder = s.SortOrder,
            ItemCount = itemCount
        };

        private Task Audit(string entity, Guid id, string action, Guid userId, string? details) =>
            _auditLogRepository.CreateAsync(new AuditLog { EntityName = entity, EntityId = id, Action = action, UserId = userId, Details = details });

        private static BaseResponse<T> Ok<T>(T data, string message) => new() { Message = message, Status = true, Data = data };

        private static BaseResponse<T> Fail<T>(string message) => new() { Message = message, Status = false, Data = default };

        private BaseResponse<T> Unexpected<T>(Exception ex, string action)
        {
            _logger.LogError(ex, "Failed to {Action}.", action);
            return Fail<T>($"Something went wrong while trying to {action}. Please try again.");
        }
    }
}
