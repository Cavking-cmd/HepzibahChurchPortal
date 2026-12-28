using System.Security.Claims;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Services.Implementations;
using ChurchPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChurchPortal.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class InventoryItemController : ControllerBase
    {
        private readonly IInventoryItemService _inventoryItemService;
        private readonly IInventorySerialService _serials;

        public InventoryItemController(IInventoryItemService inventoryItemService, IInventorySerialService serials)
        {
            _inventoryItemService = inventoryItemService;
            _serials = serials;
        }

        private Guid CurrentUserId =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _inventoryItemService.GetAll();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var result = await _inventoryItemService.GetAsync(id);
            if (result.Status) return Ok(result);
            return NotFound(result);
        }

        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateInventoryItemRequestModel model)
        {
            var result = await _inventoryItemService.CreateAsync(model, CurrentUserId);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInventoryItemModel model)
        {
            if (id != model.Id) return BadRequest("Route id and body id must match.");
            var result = await _inventoryItemService.UpdateAsync(model, CurrentUserId);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        /// <summary>Adds units to (or takes units off) an existing record, e.g. 20 more chairs.</summary>
        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpPost("{id}/adjust")]
        public async Task<IActionResult> Adjust(Guid id, [FromBody] AdjustInventoryQuantityModel model)
        {
            var result = await _inventoryItemService.AdjustQuantityAsync(id, model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        /// <summary>Combines duplicate records into one, adding their quantities together.</summary>
        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpPost("merge")]
        public async Task<IActionResult> Merge([FromBody] MergeInventoryItemsModel model)
        {
            var result = await _inventoryItemService.MergeAsync(model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        /// <summary>
        /// Printable serial-number labels (PDF, 30 per page, Avery 5160 layout). Filter by category,
        /// sub-category, location or one record; with no filter, every serial in the inventory.
        /// style: auto (default), serial (serial only) or named ("Printer S/N - ...").
        /// </summary>
        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpGet("labels")]
        public async Task<IActionResult> Labels([FromQuery] SerialLabelQuery query)
        {
            var (pdf, fileName, message) = await _serials.BuildLabelsAsync(query);
            if (pdf == null)
            {
                return NotFound(new { status = false, message });
            }

            return File(pdf, "application/pdf", fileName);
        }

        /// <summary>The serial number of every unit of one record.</summary>
        [HttpGet("{id}/units")]
        public async Task<IActionResult> Units(Guid id)
        {
            return Ok(await _serials.GetUnitsAsync(id));
        }

        /// <summary>Locations and the codes used for them in serial numbers (Auditorium = AUD).</summary>
        [HttpGet("locations")]
        public async Task<IActionResult> Locations()
        {
            var result = await _serials.GetLocationsAsync();
            return result.Status ? Ok(result) : BadRequest(result);
        }

        /// <summary>Changes a location's code; serials of everything there are updated, numbers kept.</summary>
        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpPut("locations/{id}")]
        public async Task<IActionResult> UpdateLocation(Guid id, [FromBody] UpdateInventoryLocationModel model)
        {
            var result = await _serials.UpdateLocationCodeAsync(id, model, CurrentUserId);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize(Roles = "AccountsAdmin,Admin,InventoryOfficer")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _inventoryItemService.SoftDeleteAsync(id, CurrentUserId);
            if (result.Status) return NoContent();
            return NotFound(result);
        }
    }
}
