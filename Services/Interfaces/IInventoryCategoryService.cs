using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Request;

namespace ChurchPortal.Services.Interfaces
{
    public interface IInventoryCategoryService
    {
        Task<BaseResponse<List<InventoryCategoryDto>>> GetTreeAsync(bool includeInactive);
        Task<BaseResponse<InventoryCategoryDto>> CreateCategoryAsync(SaveInventoryCategoryModel model, Guid userId);
        Task<BaseResponse<InventoryCategoryDto>> UpdateCategoryAsync(Guid id, SaveInventoryCategoryModel model, Guid userId);
        Task<BaseResponse<InventorySubCategoryDto>> CreateSubCategoryAsync(SaveInventorySubCategoryModel model, Guid userId);
        Task<BaseResponse<InventorySubCategoryDto>> UpdateSubCategoryAsync(Guid id, SaveInventorySubCategoryModel model, Guid userId);
        Task<BaseResponse<int>> MoveItemsAsync(MoveInventoryItemsModel model, Guid userId);
    }
}
