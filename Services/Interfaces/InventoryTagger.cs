using System.Text.RegularExpressions;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Church asset tags. Every inventory record gets a tag built from its group, so the tag says
    /// where it belongs: <c>HPZ-FUR-CHR-001</c> = Hepzibah, Furniture, Chairs, number 1.
    /// Categories and sub-categories each have a short code (FUR, CHR). Numbers count up within a
    /// sub-category and are never reused, even after a record is deleted.
    /// </summary>
    public static class InventoryTagger
    {
        public const string Prefix = "HPZ";
        private static readonly Regex CodePattern = new("^[A-Z0-9]{2,5}$", RegexOptions.Compiled);

        /// <summary>Codes for the standard categories; anything else gets one made from its name.</summary>
        private static readonly Dictionary<string, string> KnownCategoryCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Furniture"] = "FUR", ["Musical Instruments"] = "MUS", ["Audio Equipment"] = "AUD",
            ["Video Equipment"] = "VID", ["Lighting"] = "LGT", ["Computer Equipment"] = "CMP",
            ["Networking"] = "NET", ["Office Equipment"] = "OFC", ["Appliances"] = "APL",
            ["Electrical"] = "ELE", ["Safety Equipment"] = "SAF",
        };

        private static readonly Dictionary<string, string> KnownSubCategoryCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Chairs"] = "CHR", ["Tables"] = "TBL", ["Pulpits & Lecterns"] = "PUL", ["Storage & Cabinets"] = "CAB", ["Decor & Fixtures"] = "DEC",
            ["Pianos & Keyboards"] = "PNO", ["Guitars"] = "GTR", ["Drums & Percussion"] = "DRM", ["Instrument Amplifiers"] = "AMP", ["Instrument Accessories"] = "ACC",
            ["Speakers"] = "SPK", ["Microphones"] = "MIC", ["Wireless Microphones"] = "WMC", ["Mixers & Stage Boxes"] = "MIX",
            ["In-ear & Headphone Monitoring"] = "IEM", ["Stands"] = "STD", ["Cables & Snakes"] = "CBL",
            ["Cameras"] = "CAM", ["Lenses"] = "LNS", ["Camera Stands"] = "TRI", ["Video Switchers & Splitters"] = "SWT",
            ["Wireless Video & Intercom"] = "WVI", ["Video Monitors"] = "VMN", ["Televisions"] = "TV", ["Projectors & Screens"] = "PRJ", ["LED Walls"] = "LED",
            ["Stage Lights"] = "STL",
            ["Computers & Laptops"] = "PC", ["Monitors"] = "MON", ["Keyboards"] = "KBD", ["Mice"] = "MSE",
            ["Routers & Modems"] = "RTR", ["Firewalls"] = "FWL", ["Hubs & Adapters"] = "HUB",
            ["Printers & Scanners"] = "PRN", ["Phones"] = "PHN", ["Point of Sale"] = "POS", ["Calculators & Counters"] = "CAL",
            ["Heating & Cooling"] = "HVC", ["Kitchen"] = "KIT", ["Cleaning"] = "CLN",
            ["Power Distribution"] = "PWR", ["Extensions & Power Bars"] = "EXT",
            ["Fire & First Aid"] = "FIR",
        };

        private static readonly HashSet<string> SkipWords = new(StringComparer.OrdinalIgnoreCase) { "and", "of", "the", "for" };

        /// <summary>Null when the code is usable (2–5 capital letters or digits), otherwise why not.</summary>
        public static string? CheckCode(string code) =>
            CodePattern.IsMatch(code) ? null : "Codes are 2 to 5 capital letters or digits, e.g. CHR.";

        /// <summary>Upper-cased, trimmed code typed by a person, or null when none was given.</summary>
        public static string? CleanCode(string? code)
        {
            var cleaned = code?.Trim().ToUpperInvariant();
            return string.IsNullOrEmpty(cleaned) ? null : cleaned;
        }

        /// <summary>A code for a name that is not in <paramref name="taken"/>, e.g. "Chairs" → CHR, "Sound Desk Gear" → SDG.</summary>
        public static string MakeCode(string name, bool isCategory, ICollection<string> taken)
        {
            var known = isCategory ? KnownCategoryCodes : KnownSubCategoryCodes;
            string baseCode;
            if (known.TryGetValue(NameNormalizer.Clean(name), out var predefined))
            {
                baseCode = predefined;
            }
            else
            {
                var words = Regex.Split(name.ToUpperInvariant(), "[^A-Z0-9]+")
                    .Where(w => w.Length > 0 && !SkipWords.Contains(w))
                    .ToList();
                if (words.Count == 0)
                {
                    words.Add("ITM");
                }

                // One word: its first three letters ("Chairs" → CHA). Several: their initials ("Sound Desk Gear" → SDG).
                baseCode = words.Count == 1
                    ? words[0][..Math.Min(3, words[0].Length)]
                    : string.Concat(words.Take(3).Select(w => w[0]));
                if (baseCode.Length < 2)
                {
                    baseCode += "X";
                }
            }

            var code = baseCode;
            for (var n = 2; taken.Contains(code); n++)
            {
                code = baseCode[..Math.Min(baseCode.Length, 4)] + n;
            }

            return code;
        }

        public static string TagPrefix(string categoryCode, string subCategoryCode) => $"{Prefix}-{categoryCode}-{subCategoryCode}-";

        public static string Tag(string prefix, int number) => prefix + number.ToString("D3");

        /// <summary>The number at the end of a tag, or 0.</summary>
        public static int NumberOf(string? tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return 0;
            }

            var dash = tag.LastIndexOf('-');
            return dash >= 0 && int.TryParse(tag[(dash + 1)..], out var n) ? n : 0;
        }

        /// <summary>Gives the category and sub-category a code if they have none (tracked; does not save).</summary>
        public static async Task EnsureCodesAsync(ChurchPortalDbContext context, InventorySubCategory sub)
        {
            var category = sub.Category ?? await context.InventoryCategories.FirstAsync(c => c.Id == sub.CategoryId);
            sub.Category = category;
            if (category.Code == null)
            {
                var taken = await context.InventoryCategories.Where(c => c.Code != null).Select(c => c.Code!).ToListAsync();
                category.Code = MakeCode(category.Name, true, taken);
            }

            if (sub.Code == null)
            {
                var taken = await context.InventorySubCategories
                    .Where(s => s.CategoryId == sub.CategoryId && s.Code != null)
                    .Select(s => s.Code!)
                    .ToListAsync();
                sub.Code = MakeCode(sub.Name, false, taken);
            }
        }

        /// <summary>
        /// The next free tag in a sub-category. Counts tags already saved (deleted records included,
        /// so numbers are never reused) and tags given out earlier in this same unit of work.
        /// </summary>
        public static async Task<string> NextTagAsync(ChurchPortalDbContext context, InventorySubCategory sub)
        {
            await EnsureCodesAsync(context, sub);
            var prefix = TagPrefix(sub.Category!.Code!, sub.Code!);

            var saved = await context.InventoryItems
                .Where(i => i.AssetTag != null && i.AssetTag.StartsWith(prefix))
                .Select(i => i.AssetTag!)
                .ToListAsync();
            var pending = context.ChangeTracker.Entries<InventoryItem>()
                .Select(e => e.Entity.AssetTag)
                .Where(t => t != null && t.StartsWith(prefix))
                .Select(t => t!);

            var max = saved.Concat(pending).Select(NumberOf).DefaultIfEmpty(0).Max();
            return Tag(prefix, max + 1);
        }

        /// <summary>
        /// After a category or sub-category code changes (or a sub-category moves to another category),
        /// rewrites the tags of every record in it with the new codes, keeping their numbers. Tracked; does not save.
        /// </summary>
        public static async Task<int> RetagGroupAsync(ChurchPortalDbContext context, Guid? categoryId, Guid? subCategoryId)
        {
            var subs = await context.InventorySubCategories
                .Include(s => s.Category)
                .Where(s => (subCategoryId != null && s.Id == subCategoryId) || (categoryId != null && s.CategoryId == categoryId))
                .ToListAsync();

            var changed = 0;
            foreach (var sub in subs)
            {
                await EnsureCodesAsync(context, sub);
                var prefix = TagPrefix(sub.Category!.Code!, sub.Code!);
                var items = await context.InventoryItems.Where(i => i.SubCategoryId == sub.Id && i.AssetTag != null).ToListAsync();
                foreach (var item in items)
                {
                    var tag = Tag(prefix, NumberOf(item.AssetTag));
                    if (tag != item.AssetTag)
                    {
                        item.AssetTag = tag;
                        changed++;
                    }
                }
            }

            return changed;
        }

        /// <summary>
        /// Startup: gives every category and sub-category a code and every inventory record a tag if it
        /// has none, in display order (category, sub-category, then item name and location). Safe to run
        /// on every start; it only fills gaps.
        /// </summary>
        public static async Task EnsureAsync(ChurchPortalDbContext context, ILogger logger)
        {
            var categories = await context.InventoryCategories
                .Include(c => c.SubCategories)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .ToListAsync();

            var codesAdded = 0;
            var categoryCodes = categories.Where(c => c.Code != null).Select(c => c.Code!).ToList();
            foreach (var category in categories.Where(c => c.Code == null))
            {
                category.Code = MakeCode(category.Name, true, categoryCodes);
                categoryCodes.Add(category.Code);
                codesAdded++;
            }

            foreach (var category in categories)
            {
                var subCodes = category.SubCategories.Where(s => s.Code != null).Select(s => s.Code!).ToList();
                foreach (var sub in category.SubCategories.Where(s => s.Code == null).OrderBy(s => s.SortOrder).ThenBy(s => s.Name))
                {
                    sub.Code = MakeCode(sub.Name, false, subCodes);
                    subCodes.Add(sub.Code);
                    codesAdded++;
                }
            }

            var untagged = await context.InventoryItems
                .Include(i => i.SubCategory!)
                .ThenInclude(s => s.Category)
                .Where(i => !i.IsDeleted && i.AssetTag == null && i.SubCategoryId != null)
                .ToListAsync();

            if (codesAdded == 0 && untagged.Count == 0)
            {
                return;
            }

            var nextNumber = new Dictionary<string, int>();
            var existingTags = await context.InventoryItems.Where(i => i.AssetTag != null).Select(i => i.AssetTag!).ToListAsync();

            foreach (var item in untagged
                .OrderBy(i => i.SubCategory!.Category!.SortOrder).ThenBy(i => i.SubCategory!.Category!.Name)
                .ThenBy(i => i.SubCategory!.SortOrder).ThenBy(i => i.SubCategory!.Name)
                .ThenBy(i => i.ItemName).ThenBy(i => i.Location).ThenBy(i => i.CreatedDate))
            {
                var prefix = TagPrefix(item.SubCategory!.Category!.Code!, item.SubCategory.Code!);
                if (!nextNumber.TryGetValue(prefix, out var n))
                {
                    n = existingTags.Where(t => t.StartsWith(prefix)).Select(NumberOf).DefaultIfEmpty(0).Max() + 1;
                }

                item.AssetTag = Tag(prefix, n);
                nextNumber[prefix] = n + 1;
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Inventory tags: {Codes} codes and {Tags} asset tags added.", codesAdded, untagged.Count);
        }
    }
}
