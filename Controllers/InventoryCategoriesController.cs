using System.Security.Claims;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChurchPortal.Controllers
{
    /// <summary>Inventory categories (Furniture) and sub-categories (Chairs).</summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class InventoryCategoriesController : ControllerBase
    {
        private const string Managers = "AccountsAdmin,Admin,InventoryOfficer";
        private readonly IInventoryCategoryService _service;

        public InventoryCategoriesController(IInventoryCategoryService service)
        {
            _service = service;
        }

        private Guid CurrentUserId =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

        /// <summary>Categories with their sub-categories. ?includeInactive=true also returns deactivated ones.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
        {
            var result = await _service.GetTreeAsync(includeInactive);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize(Roles = Managers)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SaveInventoryCategoryModel model)
        {
            var result = await _service.CreateCategoryAsync(model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize(Roles = Managers)]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveInventoryCategoryModel model)
        {
            var result = await _service.UpdateCategoryAsync(id, model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize(Roles = Managers)]
        [HttpPost("subcategories")]
        public async Task<IActionResult> CreateSub([FromBody] SaveInventorySubCategoryModel model)
        {
            var result = await _service.CreateSubCategoryAsync(model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize(Roles = Managers)]
        [HttpPut("subcategories/{id}")]
        public async Task<IActionResult> UpdateSub(Guid id, [FromBody] SaveInventorySubCategoryModel model)
        {
            var result = await _service.UpdateSubCategoryAsync(id, model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        /// <summary>Files several inventory records under one sub-category.</summary>
        [Authorize(Roles = Managers)]
        [HttpPost("move-items")]
        public async Task<IActionResult> MoveItems([FromBody] MoveInventoryItemsModel model)
        {
            var result = await _service.MoveItemsAsync(model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }
    }
}
