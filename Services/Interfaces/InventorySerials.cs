using System.Text;
using System.Text.RegularExpressions;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Church serial numbers for every unit in the inventory.
    /// <para>
    /// A serial is <c>HPZ/{category}/{sub-category}/{location} {number}</c>, e.g. <c>HPZ/FUR/CHR/AUD 001</c>
    /// for chair number 1 of the chairs in the Auditorium. A record of 142 chairs in the Auditorium gets
    /// 001 to 142; the next chairs recorded in the Auditorium continue at 143. Numbers are never given out
    /// twice in a group, even after units are removed.
    /// </para>
    /// <para>
    /// <see cref="SyncAsync"/> keeps a record's units in step with its quantity, category and location.
    /// Every place that saves an inventory record calls it (the inventory page, quantity changes, merges,
    /// deletes, and items added to inventory from a reimbursement request). It only tracks changes; the
    /// caller saves.
    /// </para>
    /// </summary>
    public static class InventorySerials
    {
        /// <summary>Records with more units than this (bulk consumables) get a group code but no unit serials.</summary>
        public const int MaxUnitsPerRecord = 2000;

        private static readonly Regex CodePattern = new("^[A-Z0-9]{2,5}$", RegexOptions.Compiled);
        private static readonly HashSet<string> SkipWords = new(StringComparer.OrdinalIgnoreCase) { "and", "of", "the", "for", "room" };

        public static string Prefix(string categoryCode, string subCategoryCode, string locationCode) =>
            $"{InventoryTagger.Prefix}/{categoryCode}/{subCategoryCode}/{locationCode}";

        public static string Serial(string prefix, int number) => $"{prefix} {number:D3}";

        /// <summary>Null when the code is usable (2–5 capital letters or digits), otherwise why not.</summary>
        public static string? CheckLocationCode(string code) =>
            CodePattern.IsMatch(code) ? null : "Location codes are 2 to 5 capital letters or digits, e.g. AUD.";

        /// <summary>
        /// "HPZ/FUR/CHR/AUD 001-142", or with gaps "HPZ/FUR/CHR/AUD 001-140, 143". Long lists are cut
        /// short with the count, so the summary always fits its column.
        /// </summary>
        public static string Describe(string prefix, IEnumerable<int> numbers)
        {
            var sorted = numbers.Distinct().OrderBy(n => n).ToList();
            if (sorted.Count == 0)
            {
                return prefix;
            }

            var ranges = new List<string>();
            var start = sorted[0];
            var previous = start;
            foreach (var n in sorted.Skip(1).Append(int.MinValue))
            {
                if (n == previous + 1)
                {
                    previous = n;
                    continue;
                }

                ranges.Add(start == previous ? $"{start:D3}" : $"{start:D3}-{previous:D3}");
                start = previous = n;
            }

            var text = $"{prefix} {string.Join(", ", ranges)}";
            if (text.Length <= 190)
            {
                return text;
            }

            return $"{prefix} {sorted[0]:D3}-{sorted[^1]:D3} ({sorted.Count} units)";
        }

        // ------------------------------------------------------------------ locations

        /// <summary>A code for a location name that is not already taken, e.g. Auditorium → AUD, Main Hall → MHA.</summary>
        public static string MakeLocationCode(string name, ICollection<string> taken)
        {
            var words = Regex.Split(name.ToUpperInvariant().Replace("'", "").Replace("\u2019", ""), "[^A-Z0-9]+")
                .Where(w => w.Length > 0)
                .ToList();
            var meaningful = words.Where(w => !SkipWords.Contains(w)).ToList();
            if (meaningful.Count > 0)
            {
                words = meaningful;
            }

            string baseCode;
            if (words.Count == 0)
            {
                baseCode = "LOC";
            }
            else if (words.Count == 1)
            {
                baseCode = words[0][..Math.Min(3, words[0].Length)];
            }
            else if (words.Count == 2)
            {
                // "Children Auditorium" → CAU, "Main Hall" → MHA.
                baseCode = words[0][0] + words[1][..Math.Min(2, words[1].Length)];
            }
            else
            {
                baseCode = string.Concat(words.Take(3).Select(w => w[0]));
            }

            if (baseCode.Length < 2)
            {
                baseCode += "X";
            }

            var takenSet = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
            var code = baseCode;
            for (var n = 2; takenSet.Contains(code); n++)
            {
                code = baseCode[..Math.Min(baseCode.Length, 4)] + n;
            }

            return code;
        }

        public static string NormalizeLocation(string? name)
        {
            var normalized = NameNormalizer.Normalize(name);
            if (normalized.Length == 0)
            {
                normalized = "UNKNOWN";
            }

            return normalized.Length > 150 ? normalized[..150] : normalized;
        }

        /// <summary>The location record for an item's location text, made (tracked, not saved) if it is new.</summary>
        public static async Task<InventoryLocation> EnsureLocationAsync(ChurchPortalDbContext context, string? locationName)
        {
            var normalized = NormalizeLocation(locationName);

            var pending = context.ChangeTracker.Entries<InventoryLocation>()
                .Select(e => e.Entity)
                .FirstOrDefault(l => l.NormalizedName == normalized);
            if (pending != null)
            {
                return pending;
            }

            var existing = await context.InventoryLocations.FirstOrDefaultAsync(l => l.NormalizedName == normalized);
            if (existing != null)
            {
                return existing;
            }

            var taken = await context.InventoryLocations.Select(l => l.Code).ToListAsync();
            taken.AddRange(context.ChangeTracker.Entries<InventoryLocation>().Select(e => e.Entity.Code));

            var clean = NameNormalizer.Clean(locationName);
            if (clean.Length == 0)
            {
                clean = "Unknown";
            }

            var location = new InventoryLocation
            {
                Name = clean.Length > 150 ? clean[..150] : clean,
                NormalizedName = normalized,
                Code = MakeLocationCode(clean, taken)
            };
            context.InventoryLocations.Add(location);
            return location;
        }

        // ------------------------------------------------------------------ units

        /// <summary>The prefix a record belongs to now, or null when it is not filed under a sub-category yet.</summary>
        public static async Task<string?> PrefixForAsync(ChurchPortalDbContext context, InventoryItem item)
        {
            if (item.SubCategoryId == null)
            {
                return null;
            }

            var sub = item.SubCategory;
            if (sub == null || sub.Id != item.SubCategoryId)
            {
                sub = context.ChangeTracker.Entries<InventorySubCategory>().Select(e => e.Entity).FirstOrDefault(s => s.Id == item.SubCategoryId)
                    ?? await context.InventorySubCategories.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == item.SubCategoryId);
            }

            if (sub == null)
            {
                return null;
            }

            await InventoryTagger.EnsureCodesAsync(context, sub);
            var location = await EnsureLocationAsync(context, item.Location);
            return Prefix(sub.Category!.Code!, sub.Code!, location.Code);
        }

        /// <summary>Units of this record that are in use, saved or only tracked so far.</summary>
        private static async Task<List<InventoryUnit>> ActiveUnitsAsync(ChurchPortalDbContext context, Guid itemId)
        {
            // Saved rows come back as the tracked instances, so changes made earlier in this unit of work
            // (retired, moved to another record) are seen; filter again in memory.
            var saved = await context.InventoryUnits.Where(u => u.InventoryItemId == itemId && !u.IsDeleted).ToListAsync();
            var tracked = context.ChangeTracker.Entries<InventoryUnit>().Select(e => e.Entity);
            return saved.Concat(tracked)
                .Where(u => u.InventoryItemId == itemId && !u.IsDeleted)
                .Distinct()
                .ToList();
        }

        /// <summary>Highest number ever given out in a group (deleted units included), saved or tracked.</summary>
        private static async Task<int> HighestNumberAsync(ChurchPortalDbContext context, string prefix)
        {
            var saved = await context.InventoryUnits.Where(u => u.Prefix == prefix).MaxAsync(u => (int?)u.Number) ?? 0;
            var tracked = context.ChangeTracker.Entries<InventoryUnit>()
                .Where(e => e.Entity.Prefix == prefix)
                .Select(e => e.Entity.Number)
                .DefaultIfEmpty(0)
                .Max();
            return Math.Max(saved, tracked);
        }

        private static void Retire(InventoryUnit unit)
        {
            unit.IsDeleted = true;
            unit.RetiredDate ??= DateTime.UtcNow;
        }

        /// <summary>
        /// Makes the record's units match it: one unit per item in Quantity, all in the record's current
        /// group. Moving a record to another location or sub-category gives its units new numbers in the
        /// new group; lowering the quantity takes off the highest numbers; raising it adds the next free
        /// numbers. Deleted records lose all their units. Updates <see cref="InventoryItem.AssetTag"/>.
        /// Tracked only; the caller saves.
        /// </summary>
        public static async Task SyncAsync(ChurchPortalDbContext context, InventoryItem item)
        {
            var active = await ActiveUnitsAsync(context, item.Id);
            var prefix = item.IsDeleted ? null : await PrefixForAsync(context, item);

            if (prefix == null || item.Quantity <= 0 || item.Quantity > MaxUnitsPerRecord)
            {
                foreach (var unit in active)
                {
                    Retire(unit);
                }

                if (!item.IsDeleted)
                {
                    item.AssetTag = prefix;
                }

                return;
            }

            // Units still numbered in an old group (the record was moved) are retired.
            foreach (var unit in active.Where(u => u.Prefix != prefix))
            {
                Retire(unit);
            }

            var current = active.Where(u => u.Prefix == prefix && !u.IsDeleted).OrderBy(u => u.Number).ToList();

            if (current.Count > item.Quantity)
            {
                foreach (var unit in current.Skip(item.Quantity))
                {
                    Retire(unit);
                }

                current = current.Take(item.Quantity).ToList();
            }
            else if (current.Count < item.Quantity)
            {
                var next = await HighestNumberAsync(context, prefix) + 1;
                for (var i = current.Count; i < item.Quantity; i++, next++)
                {
                    var unit = new InventoryUnit
                    {
                        InventoryItemId = item.Id,
                        Prefix = prefix,
                        Number = next,
                        SerialNumber = Serial(prefix, next)
                    };
                    context.InventoryUnits.Add(unit);
                    current.Add(unit);
                }
            }

            item.AssetTag = Describe(prefix, current.Select(u => u.Number));
        }

        /// <summary>
        /// Moves the units of <paramref name="from"/> that are in the same group as <paramref name="to"/>
        /// onto <paramref name="to"/>, so merged records keep the serial numbers already on their labels.
        /// </summary>
        public static async Task MoveUnitsAsync(ChurchPortalDbContext context, InventoryItem from, InventoryItem to)
        {
            var prefix = await PrefixForAsync(context, to);
            if (prefix == null)
            {
                return;
            }

            foreach (var unit in (await ActiveUnitsAsync(context, from.Id)).Where(u => u.Prefix == prefix))
            {
                unit.InventoryItemId = to.Id;
            }
        }

        /// <summary>
        /// After a category, sub-category or location code changes, rewrites the serials of the records
        /// in it with the new code, keeping each unit's number. If the new group already uses one of those
        /// numbers, that record gets fresh numbers instead. Tracked only; the caller saves.
        /// </summary>
        public static async Task<int> RetagAsync(ChurchPortalDbContext context, IReadOnlyCollection<InventoryItem> items)
        {
            var changed = 0;
            foreach (var item in items.Where(i => !i.IsDeleted))
            {
                var prefix = await PrefixForAsync(context, item);
                var active = await ActiveUnitsAsync(context, item.Id);
                if (prefix == null || active.All(u => u.Prefix == prefix))
                {
                    await SyncAsync(context, item);
                    continue;
                }

                var numbers = active.Select(u => u.Number).ToList();
                var clash = await context.InventoryUnits.AnyAsync(u => u.Prefix == prefix && u.InventoryItemId != item.Id && numbers.Contains(u.Number)) ||
                    context.ChangeTracker.Entries<InventoryUnit>().Any(e =>
                        e.Entity.Prefix == prefix && e.Entity.InventoryItemId != item.Id && numbers.Contains(e.Entity.Number));
                if (!clash && numbers.Distinct().Count() == numbers.Count)
                {
                    foreach (var unit in active)
                    {
                        unit.Prefix = prefix;
                        unit.SerialNumber = Serial(prefix, unit.Number);
                    }
                }

                await SyncAsync(context, item);
                changed++;
            }

            return changed;
        }

        /// <summary>Records in a category, sub-category or location (tracked), for <see cref="RetagAsync"/>.</summary>
        public static async Task<List<InventoryItem>> ItemsInGroupAsync(ChurchPortalDbContext context, Guid? categoryId, Guid? subCategoryId, string? normalizedLocation)
        {
            var query = context.InventoryItems.Include(i => i.SubCategory!).ThenInclude(s => s.Category).Where(i => !i.IsDeleted);
            if (subCategoryId != null)
            {
                query = query.Where(i => i.SubCategoryId == subCategoryId);
            }
            else if (categoryId != null)
            {
                query = query.Where(i => i.SubCategory != null && i.SubCategory.CategoryId == categoryId);
            }

            var items = await query.ToListAsync();
            return normalizedLocation == null
                ? items
                : items.Where(i => NormalizeLocation(i.Location) == normalizedLocation).ToList();
        }
    }
}
