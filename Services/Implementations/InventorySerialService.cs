using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using ChurchPortal.Services.Implementations.Reporting;
using ChurchPortal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChurchPortal.Services.Implementations
{
    public class InventoryLocationDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int Records { get; set; }
        public int Units { get; set; }
    }

    public class UpdateInventoryLocationModel
    {
        public string? Code { get; set; }
    }

    public class SerialLabelQuery
    {
        public Guid? CategoryId { get; set; }
        public Guid? SubCategoryId { get; set; }
        public string? Location { get; set; }
        public Guid? ItemId { get; set; }

        /// <summary>auto (default): item name + S/N on records of up to 5 units, serial only on bigger ones; serial; named.</summary>
        public string? Style { get; set; }

        /// <summary>Print dashed cut lines around each label (for plain paper). Default true.</summary>
        public bool? CutLines { get; set; }
    }

    public class InventoryUnitDto
    {
        public string SerialNumber { get; set; } = string.Empty;
        public int Number { get; set; }
    }

    public interface IInventorySerialService
    {
        Task<BaseResponse<List<InventoryLocationDto>>> GetLocationsAsync();
        Task<BaseResponse<InventoryLocationDto>> UpdateLocationCodeAsync(Guid id, UpdateInventoryLocationModel model, Guid userId);
        Task<BaseResponse<List<InventoryUnitDto>>> GetUnitsAsync(Guid itemId);

        /// <summary>The label PDF, or null with a message when nothing matches.</summary>
        Task<(byte[]? Pdf, string FileName, string? Message)> BuildLabelsAsync(SerialLabelQuery query);
    }

    /// <summary>Location codes and printable serial-number labels for the inventory.</summary>
    public class InventorySerialService : IInventorySerialService
    {
        /// <summary>Records with up to this many units print "Item S/N - serial" labels in auto style.</summary>
        private const int NamedLabelLimit = 5;

        private readonly ChurchPortalDbContext _context;
        private readonly ILogger<InventorySerialService> _logger;

        public InventorySerialService(ChurchPortalDbContext context, ILogger<InventorySerialService> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static BaseResponse<T> Ok<T>(T data, string message = "OK") => new() { Status = true, Message = message, Data = data };
        private static BaseResponse<T> Fail<T>(string message) => new() { Status = false, Message = message };

        public async Task<BaseResponse<List<InventoryLocationDto>>> GetLocationsAsync()
        {
            try
            {
                var locations = await _context.InventoryLocations.AsNoTracking().Where(l => !l.IsDeleted).OrderBy(l => l.Name).ToListAsync();
                var items = await _context.InventoryItems.AsNoTracking()
                    .Where(i => !i.IsDeleted)
                    .Select(i => new { i.Location, i.Quantity })
                    .ToListAsync();
                var units = await _context.InventoryUnits.AsNoTracking()
                    .Where(u => !u.IsDeleted)
                    .GroupBy(u => u.Prefix)
                    .Select(g => new { Prefix = g.Key, Count = g.Count() })
                    .ToListAsync();

                var byLocation = items
                    .GroupBy(i => InventorySerials.NormalizeLocation(i.Location))
                    .ToDictionary(g => g.Key, g => g.Count());

                var result = locations.Select(l => new InventoryLocationDto
                {
                    Id = l.Id,
                    Name = l.Name,
                    Code = l.Code,
                    Records = byLocation.TryGetValue(l.NormalizedName, out var n) ? n : 0,
                    Units = units.Where(u => u.Prefix.EndsWith("/" + l.Code)).Sum(u => u.Count)
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load inventory locations.");
                return Fail<List<InventoryLocationDto>>("Could not load the locations.");
            }
        }

        public async Task<BaseResponse<InventoryLocationDto>> UpdateLocationCodeAsync(Guid id, UpdateInventoryLocationModel model, Guid userId)
        {
            try
            {
                var location = await _context.InventoryLocations.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);
                if (location == null)
                {
                    return Fail<InventoryLocationDto>("That location was not found.");
                }

                var code = InventoryTagger.CleanCode(model.Code);
                if (code == null)
                {
                    return Fail<InventoryLocationDto>("Enter a code, e.g. AUD.");
                }

                var error = InventorySerials.CheckLocationCode(code);
                if (error != null)
                {
                    return Fail<InventoryLocationDto>(error);
                }

                if (await _context.InventoryLocations.AnyAsync(l => l.Id != id && l.Code == code))
                {
                    return Fail<InventoryLocationDto>($"{code} is already used by another location.");
                }

                var old = location.Code;
                if (old != code)
                {
                    location.Code = code;
                    location.UpdatedDate = DateTime.UtcNow;

                    // Every record in this location takes the new code; unit numbers stay the same.
                    var items = await InventorySerials.ItemsInGroupAsync(_context, null, null, location.NormalizedName);
                    var changed = await InventorySerials.RetagAsync(_context, items);
                    _context.AuditLogs.Add(new AuditLog
                    {
                        EntityName = nameof(InventoryLocation),
                        EntityId = location.Id,
                        Action = "UpdateCode",
                        UserId = userId,
                        Details = $"{location.Name}: code {old} → {code}; {changed} record(s) re-numbered."
                    });
                    await _context.SaveChangesAsync();
                }

                var all = await GetLocationsAsync();
                var dto = all.Data?.FirstOrDefault(l => l.Id == id) ?? new InventoryLocationDto { Id = id, Name = location.Name, Code = code };
                return Ok(dto, old == code ? "No change." : $"{location.Name} is now {code}. Serial numbers were updated.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not change a location code.");
                return Fail<InventoryLocationDto>("Something went wrong while saving the code.");
            }
        }

        public async Task<BaseResponse<List<InventoryUnitDto>>> GetUnitsAsync(Guid itemId)
        {
            var units = await _context.InventoryUnits.AsNoTracking()
                .Where(u => u.InventoryItemId == itemId && !u.IsDeleted)
                .OrderBy(u => u.Prefix).ThenBy(u => u.Number)
                .Select(u => new InventoryUnitDto { SerialNumber = u.SerialNumber, Number = u.Number })
                .ToListAsync();
            return Ok(units);
        }

        public async Task<(byte[]? Pdf, string FileName, string? Message)> BuildLabelsAsync(SerialLabelQuery query)
        {
            var items = _context.InventoryItems.AsNoTracking()
                .Include(i => i.SubCategory!)
                .ThenInclude(s => s.Category)
                .Where(i => !i.IsDeleted && i.SubCategoryId != null);

            if (query.ItemId != null)
            {
                items = items.Where(i => i.Id == query.ItemId);
            }

            if (query.SubCategoryId != null)
            {
                items = items.Where(i => i.SubCategoryId == query.SubCategoryId);
            }
            else if (query.CategoryId != null)
            {
                items = items.Where(i => i.SubCategory != null && i.SubCategory.CategoryId == query.CategoryId);
            }

            var records = await items.ToListAsync();
            if (!string.IsNullOrWhiteSpace(query.Location))
            {
                var wanted = InventorySerials.NormalizeLocation(query.Location);
                records = records.Where(i => InventorySerials.NormalizeLocation(i.Location) == wanted).ToList();
            }

            var ids = records.Select(r => r.Id).ToList();
            var units = await _context.InventoryUnits.AsNoTracking()
                .Where(u => !u.IsDeleted && ids.Contains(u.InventoryItemId))
                .Select(u => new { u.InventoryItemId, u.Prefix, u.Number, u.SerialNumber })
                .ToListAsync();

            if (units.Count == 0)
            {
                return (null, string.Empty, "There are no serial numbers to print for that selection.");
            }

            var style = (query.Style ?? "auto").Trim().ToLowerInvariant();
            var unitsByItem = units.GroupBy(u => u.InventoryItemId).ToDictionary(g => g.Key, g => g.ToList());

            // One section per sub-category, in display order; inside it by location, then serial.
            var sections = records
                .Where(r => unitsByItem.ContainsKey(r.Id))
                .GroupBy(r => r.SubCategoryId)
                .OrderBy(g => g.First().SubCategory!.Category!.SortOrder).ThenBy(g => g.First().SubCategory!.Category!.Name)
                .ThenBy(g => g.First().SubCategory!.SortOrder).ThenBy(g => g.First().SubCategory!.Name)
                .Select(g =>
                {
                    var sub = g.First().SubCategory!;
                    var labels = g
                        .SelectMany(r => unitsByItem[r.Id].Select(u => new { Record = r, Unit = u }))
                        .OrderBy(x => x.Unit.Prefix).ThenBy(x => x.Unit.Number)
                        .Select(x =>
                        {
                            var named = style switch
                            {
                                "serial" => false,
                                "named" => true,
                                _ => x.Record.Quantity <= NamedLabelLimit
                            };
                            return new SerialLabel(x.Unit.SerialNumber, named ? x.Record.ItemName : null);
                        })
                        .ToList();
                    return new SerialLabelSection($"{sub.Category!.Name} > {sub.Name}", labels);
                })
                .ToList();

            var pdf = new SerialLabelSheet("RCCG Hephzibah Parish", query.CutLines ?? true).Build(sections);

            string fileName;
            if (query.ItemId != null && records.Count == 1)
            {
                fileName = $"Serials-{Slug(records[0].ItemName)}.pdf";
            }
            else if (sections.Count == 1)
            {
                fileName = $"Serials-{Slug(sections[0].Title.Replace(">", " "))}.pdf";
            }
            else
            {
                fileName = $"Serials-{DateTime.UtcNow:yyyy-MM-dd}.pdf";
            }

            return (pdf, fileName, null);
        }

        private static string Slug(string value)
        {
            var chars = value.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
            var slug = string.Join("-", new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
            return slug.Length == 0 ? "inventory" : slug.Length > 60 ? slug[..60] : slug;
        }
    }
}
