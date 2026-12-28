using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Core.Entities;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;

namespace ChurchPortal.Services.Implementations
{
    public class InventoryItemService : IInventoryItemService
    {
        private readonly IInventoryItemRepository _inventoryItemRepository;
        private readonly IInventoryCategoryRepository _categoryRepository;
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUnitOfWork _unitOfWork;

        public InventoryItemService(
            IInventoryItemRepository inventoryItemRepository,
            IInventoryCategoryRepository categoryRepository,
            IAuditLogRepository auditLogRepository,
            IUnitOfWork unitOfWork)
        {
            _inventoryItemRepository = inventoryItemRepository;
            _categoryRepository = categoryRepository;
            _auditLogRepository = auditLogRepository;
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Every item must be filed under a sub-category. A new item needs an active one; an
        /// existing item may keep the sub-category it already has even if that was deactivated.
        /// </summary>
        private async Task<(InventorySubCategory? Sub, string? Error)> ResolveSubCategoryAsync(Guid? subCategoryId, Guid? currentId)
        {
            if (subCategoryId == null || subCategoryId == Guid.Empty)
            {
                return (null, "Choose a category and sub-category for this item.");
            }

            var sub = await _categoryRepository.GetSubCategoryAsync(subCategoryId.Value);
            if (sub == null || sub.Category == null || sub.Category.IsDeleted)
            {
                return (null, "The selected sub-category does not exist.");
            }

            if ((!sub.IsActive || !sub.Category.IsActive) && sub.Id != currentId)
            {
                return (null, $"{sub.Category.Name} → {sub.Name} is no longer in use. Choose another sub-category.");
            }

            return (sub, null);
        }

        private static InventoryItemDto ToDto(InventoryItem i) => new InventoryItemDto
        {
            Id = i.Id,
            ItemName = i.ItemName,
            Category = i.SubCategory?.Category?.Name ?? i.Category,
            CategoryId = i.SubCategory?.CategoryId,
            SubCategoryId = i.SubCategoryId,
            SubCategory = i.SubCategory?.Name,
            Quantity = i.Quantity,
            Location = i.Location,
            Condition = i.Condition,
            PurchaseDate = i.PurchaseDate,
            Value = i.Value,
            Description = i.Description,
            Custodian = i.Custodian,
            SerialNumber = i.SerialNumber,
            AssetTag = i.AssetTag,
            LastVerifiedDate = i.LastVerifiedDate
        };

        public async Task<BaseResponse<InventoryItemDto>> CreateAsync(CreateInventoryItemRequestModel model, Guid userId)
        {
            try
            {
                if (Validator.CheckNull(model) || Validator.CheckString(model.ItemName))
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Item name is required.", Status = false, Data = null };
                }
                if (Validator.CheckNegative(model.Quantity))
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Quantity cannot be negative.", Status = false, Data = null };
                }

                var (sub, subError) = await ResolveSubCategoryAsync(model.SubCategoryId, null);
                if (sub == null)
                {
                    return new BaseResponse<InventoryItemDto> { Message = subError, Status = false, Data = null };
                }

                var item = new InventoryItem
                {
                    ItemName = model.ItemName,
                    Category = sub.Category!.Name,
                    SubCategoryId = sub.Id,
                    SubCategory = sub,
                    Quantity = model.Quantity,
                    Location = model.Location,
                    Condition = model.Condition,
                    PurchaseDate = Validator.AsUtc(model.PurchaseDate),
                    Value = model.Value,
                    Description = model.Description,
                    Custodian = model.Custodian,
                    SerialNumber = model.SerialNumber,
                    LastVerifiedDate = Validator.AsUtc(model.LastVerifiedDate)
                };

                await _inventoryItemRepository.CreateAsync(item);
                // One church serial per unit, e.g. HPZ/FUR/CHR/AUD 001 to 142.
                await _categoryRepository.SyncSerialsAsync(item);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(InventoryItem),
                    EntityId = item.Id,
                    Action = "Create",
                    UserId = userId
                });
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<InventoryItemDto> { Message = "Inventory item created successfully.", Status = true, Data = ToDto(item) };
            }
            catch (Exception ex)
            {
                return new BaseResponse<InventoryItemDto> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<ICollection<InventoryItemDto>>> GetAll()
        {
            try
            {
                var items = await _inventoryItemRepository.GetAllWithCategoriesAsync();
                return new BaseResponse<ICollection<InventoryItemDto>> { Message = "Inventory items found", Status = true, Data = items.Select(ToDto).ToList() };
            }
            catch (Exception ex)
            {
                return new BaseResponse<ICollection<InventoryItemDto>> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<InventoryItemDto>> GetAsync(Guid id)
        {
            var item = await _inventoryItemRepository.GetByIdAsync(id);
            if (item == null)
            {
                return new BaseResponse<InventoryItemDto> { Message = "Inventory item not found.", Status = false, Data = null };
            }
            return new BaseResponse<InventoryItemDto> { Message = "Inventory item found", Status = true, Data = ToDto(item) };
        }

        public async Task<BaseResponse<InventoryItemDto>> UpdateAsync(UpdateInventoryItemModel model, Guid userId)
        {
            try
            {
                var item = await _inventoryItemRepository.GetByIdAsync(model.Id);
                if (item == null)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Inventory item not found.", Status = false, Data = null };
                }

                var (sub, subError) = await ResolveSubCategoryAsync(model.SubCategoryId, item.SubCategoryId);
                if (sub == null)
                {
                    return new BaseResponse<InventoryItemDto> { Message = subError, Status = false, Data = null };
                }

                var oldTag = item.AssetTag;
                item.ItemName = model.ItemName;
                item.SubCategoryId = sub.Id;
                item.Category = sub.Category!.Name;
                item.Quantity = model.Quantity;
                item.Location = model.Location;
                item.Condition = model.Condition;
                item.PurchaseDate = Validator.AsUtc(model.PurchaseDate);
                item.Value = model.Value;
                item.Description = model.Description;
                item.Custodian = model.Custodian;
                item.SerialNumber = model.SerialNumber;
                item.LastVerifiedDate = Validator.AsUtc(model.LastVerifiedDate);

                // Moved to another sub-category or location: its units get numbers in the new group.
                // Quantity changed: units are added or taken off.
                await _categoryRepository.SyncSerialsAsync(item);

                await _inventoryItemRepository.Update(item);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(InventoryItem),
                    EntityId = item.Id,
                    Action = "Update",
                    UserId = userId,
                    Details = oldTag != null && oldTag != item.AssetTag ? $"Serial numbers {oldTag} → {item.AssetTag}." : null
                });
                await _unitOfWork.SaveChangesAsync();

                var dto = ToDto(item);
                dto.Category = sub.Category!.Name;
                dto.CategoryId = sub.CategoryId;
                dto.SubCategory = sub.Name;
                return new BaseResponse<InventoryItemDto> { Message = "Inventory item updated successfully.", Status = true, Data = dto };
            }
            catch (Exception ex)
            {
                return new BaseResponse<InventoryItemDto> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<InventoryItemDto>> AdjustQuantityAsync(Guid id, AdjustInventoryQuantityModel model, Guid userId)
        {
            try
            {
                if (model.Change == 0)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Enter how many to add or take off.", Status = false };
                }

                var item = (await _categoryRepository.GetItemsAsync([id])).FirstOrDefault();
                if (item == null)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Inventory item not found.", Status = false };
                }

                var before = item.Quantity;
                var after = (long)before + model.Change;
                if (after < 0)
                {
                    return new BaseResponse<InventoryItemDto>
                    {
                        Message = $"Only {before} {item.ItemName} on record, so you can't take off {-model.Change}.",
                        Status = false
                    };
                }

                if (after > int.MaxValue)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "That quantity is too large.", Status = false };
                }

                item.Quantity = (int)after;
                await _categoryRepository.SyncSerialsAsync(item);
                var reason = model.Reason?.Trim();
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(InventoryItem),
                    EntityId = item.Id,
                    Action = model.Change > 0 ? "AddUnits" : "RemoveUnits",
                    UserId = userId,
                    Details = $"Quantity {before} → {after} ({(model.Change > 0 ? "+" : "")}{model.Change})." +
                        (string.IsNullOrEmpty(reason) ? "" : $" Reason: {reason}")
                });
                await _unitOfWork.SaveChangesAsync();

                return await LoadDtoAsync(item.Id,
                    $"{item.ItemName}: {before} → {after}.");
            }
            catch (Exception ex)
            {
                return new BaseResponse<InventoryItemDto> { Message = ex.Message, Status = false };
            }
        }

        public async Task<BaseResponse<InventoryItemDto>> MergeAsync(MergeInventoryItemsModel model, Guid userId)
        {
            try
            {
                var mergeIds = (model.MergeIds ?? []).Where(x => x != model.KeepId).Distinct().ToList();
                if (mergeIds.Count == 0)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Select at least two records to merge.", Status = false };
                }

                var items = await _categoryRepository.GetItemsAsync(mergeIds.Append(model.KeepId).ToList());
                var keep = items.FirstOrDefault(i => i.Id == model.KeepId);
                var others = items.Where(i => i.Id != model.KeepId).ToList();
                if (keep == null || others.Count != mergeIds.Count)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "Some of those records no longer exist. Refresh and try again.", Status = false };
                }

                var total = keep.Quantity + others.Sum(i => (long)i.Quantity);
                if (total > int.MaxValue)
                {
                    return new BaseResponse<InventoryItemDto> { Message = "That quantity is too large.", Status = false };
                }

                var before = keep.Quantity;
                keep.Quantity = (int)total;
                foreach (var other in others)
                {
                    // Units already labelled in the same group stay with their numbers.
                    await _categoryRepository.MoveUnitsAsync(other, keep);
                    other.IsDeleted = true;
                    await _categoryRepository.SyncSerialsAsync(other);
                    if (string.IsNullOrWhiteSpace(keep.SerialNumber) && !string.IsNullOrWhiteSpace(other.SerialNumber))
                    {
                        keep.SerialNumber = other.SerialNumber;
                    }

                    await _auditLogRepository.CreateAsync(new AuditLog
                    {
                        EntityName = nameof(InventoryItem),
                        EntityId = other.Id,
                        Action = "MergedInto",
                        UserId = userId,
                        Details = $"{other.Quantity} × \"{other.ItemName}\" ({other.Location}) merged into \"{keep.ItemName}\" ({keep.Id})."
                    });
                }

                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(InventoryItem),
                    EntityId = keep.Id,
                    Action = "Merge",
                    UserId = userId,
                    Details = $"Merged {others.Count} record(s). Quantity {before} → {keep.Quantity}."
                });
                await _categoryRepository.SyncSerialsAsync(keep);
                await _unitOfWork.SaveChangesAsync();

                return await LoadDtoAsync(keep.Id,
                    $"Merged {others.Count + 1} records into \"{keep.ItemName}\" ({keep.Quantity} in total).");
            }
            catch (Exception ex)
            {
                return new BaseResponse<InventoryItemDto> { Message = ex.Message, Status = false };
            }
        }

        private async Task<BaseResponse<InventoryItemDto>> LoadDtoAsync(Guid id, string message)
        {
            var all = await _inventoryItemRepository.GetAllWithCategoriesAsync();
            var item = all.FirstOrDefault(i => i.Id == id);
            return new BaseResponse<InventoryItemDto> { Message = message, Status = true, Data = item == null ? null : ToDto(item) };
        }

        public async Task<BaseResponse<bool>> SoftDeleteAsync(Guid id, Guid userId)
        {
            try
            {
                var item = await _inventoryItemRepository.GetByIdAsync(id);
                if (item == null)
                {
                    return new BaseResponse<bool> { Message = "Inventory item not found.", Status = false, Data = false };
                }

                await _inventoryItemRepository.SoftDeleteAsync(item);
                item.IsDeleted = true;
                await _categoryRepository.SyncSerialsAsync(item);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(InventoryItem),
                    EntityId = item.Id,
                    Action = "Delete",
                    UserId = userId
                });
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<bool> { Message = "Inventory item deleted successfully.", Status = true, Data = true };
            }
            catch (Exception ex)
            {
                return new BaseResponse<bool> { Message = ex.Message, Status = false, Data = false };
            }
        }
    }
}
