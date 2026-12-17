using System.Text.RegularExpressions;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Runs at startup after <see cref="InventorySeeder"/>. Files any item that has no sub-category
    /// (only possible for items created outside the app) by its name where that's clear, e.g.
    /// "chair" → Furniture → Chairs. Anything left shows as "Not sorted yet" in the app.
    /// </summary>
    public static class InventoryCategorySeeder
    {
        /// <summary>
        /// Checked in order; the first match wins. Optional "when" limits a rule to items whose old
        /// typed category contains that text (so a musical keyboard isn't filed as a computer one).
        /// </summary>
        private static readonly (string Pattern, string? When, string Category, string Sub)[] Rules =
        [
            (@"in-?ear", null, "Audio Equipment", "In-ear & Headphone Monitoring"),
            (@"chair", null, "Furniture", "Chairs"),
            (@"table", null, "Furniture", "Tables"),
            (@"pulpit|lectern|podium", null, "Furniture", "Pulpits & Lecterns"),
            (@"cabinet|shel(f|ves)|hanger|cupboard|locker", null, "Furniture", "Storage & Cabinets"),
            (@"clock|banner|curtain", null, "Furniture", "Decor & Fixtures"),
            (@"mic(rophone)?s?\s*stand", null, "Audio Equipment", "Stands"),
            (@"\bmic", null, "Audio Equipment", "Microphones"),
            (@"wireless\s*mic|receiver", null, "Audio Equipment", "Wireless Microphones"),
            (@"speaker|woofer", null, "Audio Equipment", "Speakers"),
            (@"headphone|head\s*amp", null, "Audio Equipment", "In-ear & Headphone Monitoring"),
            (@"mixer|stage\s*box", null, "Audio Equipment", "Mixers & Stage Boxes"),
            (@"\bamp\b|amplifier", null, "Musical Instruments", "Instrument Amplifiers"),
            (@"synthesi[sz]er|piano|organ", null, "Musical Instruments", "Pianos & Keyboards"),
            (@"keyboard", "music", "Musical Instruments", "Pianos & Keyboards"),
            (@"guitar\s*stand|instrument\s*stand|pedal", null, "Musical Instruments", "Instrument Accessories"),
            (@"guitar|\bbass\b", null, "Musical Instruments", "Guitars"),
            (@"drum|[kc]onga|cymbal|tambourine", null, "Musical Instruments", "Drums & Percussion"),
            (@"light", null, "Lighting", "Stage Lights"),
            (@"television|\btv\b", null, "Video Equipment", "Televisions"),
            (@"switcher|splitter", null, "Video Equipment", "Video Switchers & Splitters"),
            (@"camera\s*stand|tripod", null, "Video Equipment", "Camera Stands"),
            (@"projector|screen", null, "Video Equipment", "Projectors & Screens"),
            (@"camera", null, "Video Equipment", "Cameras"),
            (@"\blens", null, "Video Equipment", "Lenses"),
            (@"snake|cable", null, "Audio Equipment", "Cables & Snakes"),
            (@"keyboard", null, "Computer Equipment", "Keyboards"),
            (@"mouse|mice", null, "Computer Equipment", "Mice"),
            (@"monitor", null, "Computer Equipment", "Monitors"),
            (@"desktop|desktor|\bcpu\b|computer|laptop", null, "Computer Equipment", "Computers & Laptops"),
            (@"router|rowter|modem", null, "Networking", "Routers & Modems"),
            (@"firewall", null, "Networking", "Firewalls"),
            (@"\bhub\b|\bpoe\b|network switch", null, "Networking", "Hubs & Adapters"),
            (@"printer|scanner|copier", null, "Office Equipment", "Printers & Scanners"),
            (@"phone", null, "Office Equipment", "Phones"),
            (@"\bpos\b", null, "Office Equipment", "Point of Sale"),
            (@"calculator|counter", null, "Office Equipment", "Calculators & Counters"),
            (@"\bfan\b|air\s*condition|heater|cooling", null, "Appliances", "Heating & Cooling"),
            (@"fridge|refrigerator|coffee|dispenser|bbq|grill|microwave|kettle|freezer", null, "Appliances", "Kitchen"),
            (@"vacuum|mop", null, "Appliances", "Cleaning"),
            (@"distribution\s*board|breaker", null, "Electrical", "Power Distribution"),
            (@"extender|extension|power\s*bar|surge", null, "Electrical", "Extensions & Power Bars"),
            (@"extinguisher|first\s*aid|smoke", null, "Safety Equipment", "Fire & First Aid"),
        ];

        public static async Task RunAsync(ChurchPortalDbContext context, ILogger logger)
        {
            var unsorted = await context.InventoryItems
                .Where(i => !i.IsDeleted && i.SubCategoryId == null)
                .ToListAsync();
            if (unsorted.Count == 0)
            {
                return;
            }

            var subs = await InventoryCatalog.EnsureTaxonomyAsync(context);
            // Save any new sub-categories before items are pointed at them.
            await context.SaveChangesAsync();
            var sorted = 0;
            foreach (var item in unsorted)
            {
                var name = item.ItemName ?? string.Empty;
                var oldCategory = item.Category ?? string.Empty;
                foreach (var rule in Rules)
                {
                    if (rule.When != null && !oldCategory.Contains(rule.When, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!Regex.IsMatch(name, rule.Pattern, RegexOptions.IgnoreCase) ||
                        !subs.TryGetValue((rule.Category, rule.Sub), out var sub))
                    {
                        continue;
                    }

                    item.SubCategoryId = sub.Id;
                    item.SubCategory = sub;
                    item.Category = rule.Category;
                    sorted++;
                    break;
                }
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Inventory: filed {Sorted} of {Total} unsorted items by name.", sorted, unsorted.Count);
        }
    }
}
