using System.Text.RegularExpressions;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Codes for inventory categories and sub-categories (FUR, CHR), used in the church serial numbers
    /// built by <see cref="InventorySerials"/>: <c>HPZ/FUR/CHR/AUD 001</c> = Hepzibah, Furniture, Chairs,
    /// Auditorium, unit 1. Also fills in codes and serials at startup.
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
        /// After a category or sub-category code changes (or a sub-category moves to another category),
        /// rewrites the serial numbers of every record in it with the new codes, keeping their numbers.
        /// Tracked; does not save.
        /// </summary>
        public static async Task<int> RetagGroupAsync(ChurchPortalDbContext context, Guid? categoryId, Guid? subCategoryId)
        {
            if (categoryId == null && subCategoryId == null)
            {
                return 0;
            }

            var items = await InventorySerials.ItemsInGroupAsync(context, categoryId, subCategoryId, null);
            return await InventorySerials.RetagAsync(context, items);
        }

        /// <summary>
        /// Startup: gives every category and sub-category a code if it has none, and gives every
        /// inventory record its unit serial numbers (HPZ/FUR/CHR/AUD 001 ...) if it does not have them
        /// yet, in display order (category, sub-category, location, then item name). Safe to run on every
        /// start; after the first run it only fills gaps. Never stops the app from starting.
        /// </summary>
        public static async Task EnsureAsync(ChurchPortalDbContext context, ILogger logger)
        {
            try
            {
                await FillCodesAndSerialsAsync(context, logger);
            }
            catch (Exception ex)
            {
                // Most likely the database has not been updated yet (dotnet ef database update).
                logger.LogError(ex, "Inventory serial numbers could not be filled in at startup. Has the latest migration been applied?");
                context.ChangeTracker.Clear();
            }
        }

        private static async Task FillCodesAndSerialsAsync(ChurchPortalDbContext context, ILogger logger)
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

            // Records not on the serial system yet: old "HPZ-FUR-CHR-001" tags, or no tag at all.
            var pending = await context.InventoryItems
                .Include(i => i.SubCategory!)
                .ThenInclude(s => s.Category)
                .Where(i => !i.IsDeleted && i.SubCategoryId != null &&
                            (i.AssetTag == null || !i.AssetTag.StartsWith(Prefix + "/")))
                .ToListAsync();

            if (codesAdded > 0)
            {
                await context.SaveChangesAsync();
            }

            if (pending.Count == 0)
            {
                return;
            }

            var ordered = pending
                .OrderBy(i => i.SubCategory!.Category!.SortOrder).ThenBy(i => i.SubCategory!.Category!.Name)
                .ThenBy(i => i.SubCategory!.SortOrder).ThenBy(i => i.SubCategory!.Name)
                .ThenBy(i => InventorySerials.NormalizeLocation(i.Location))
                .ThenBy(i => i.ItemName).ThenBy(i => i.CreatedDate)
                .ToList();

            // Saved in batches so a big inventory does not build one huge transaction.
            var done = 0;
            foreach (var item in ordered)
            {
                await InventorySerials.SyncAsync(context, item);
                done++;
                if (done % 50 == 0)
                {
                    await context.SaveChangesAsync();
                }
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Inventory serials: {Codes} codes added; {Records} records given unit serial numbers.", codesAdded, done);
        }
    }
}
