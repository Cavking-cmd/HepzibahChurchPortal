using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// The church's inventory from the spreadsheet "Inventory (Hepzibah Parish) - Nov 9", sheet
    /// "Inventory (Edited MA)": 140 records, 641 units, $174,355.00 in total (unit cost × quantity).
    /// Every record is filed under a category and sub-category (e.g. Furniture → Chairs) so like
    /// items are grouped and counted together. Rows that were exact duplicates in the sheet are
    /// combined into one record with the total quantity.
    ///
    /// <see cref="InventorySeeder"/> loads this once (see <see cref="Version"/>), replacing whatever
    /// inventory was there before. After that the inventory is managed in the app.
    /// </summary>
    public static class InventoryCatalog
    {
        /// <summary>Changing this makes the next server start replace the inventory with this list again.</summary>
        public const string Version = "2026-11-09";

        public static readonly DateTime DefaultPurchaseDate = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public const string DefaultCustodian = "Church Admin";

        /// <summary>Categories and their sub-categories, in display order.</summary>
        public static readonly (string Category, string[] SubCategories)[] Taxonomy =
        [
            ("Furniture", new[] { "Chairs", "Tables", "Pulpits & Lecterns", "Storage & Cabinets", "Decor & Fixtures" }),
            ("Musical Instruments", new[] { "Pianos & Keyboards", "Guitars", "Drums & Percussion", "Instrument Amplifiers", "Instrument Accessories" }),
            ("Audio Equipment", new[] { "Speakers", "Microphones", "Wireless Microphones", "Mixers & Stage Boxes", "In-ear & Headphone Monitoring", "Stands", "Cables & Snakes" }),
            ("Video Equipment", new[] { "Cameras", "Lenses", "Camera Stands", "Video Switchers & Splitters", "Wireless Video & Intercom", "Video Monitors", "Televisions", "Projectors & Screens", "LED Walls" }),
            ("Lighting", new[] { "Stage Lights" }),
            ("Computer Equipment", new[] { "Computers & Laptops", "Monitors", "Keyboards", "Mice" }),
            ("Networking", new[] { "Routers & Modems", "Firewalls", "Hubs & Adapters" }),
            ("Office Equipment", new[] { "Printers & Scanners", "Phones", "Point of Sale", "Calculators & Counters" }),
            ("Appliances", new[] { "Heating & Cooling", "Kitchen", "Cleaning" }),
            ("Electrical", new[] { "Power Distribution", "Extensions & Power Bars" }),
            ("Safety Equipment", new[] { "Fire & First Aid" }),
        ];

        /// <summary>One inventory record. Value is the cost of one unit.</summary>
        public sealed record CatalogRecord(
            string ItemName,
            string Description,
            string Category,
            string SubCategory,
            int Quantity,
            string Location,
            ItemCondition Condition,
            decimal Value,
            string? SerialNumber);

        public static readonly CatalogRecord[] Records =
        [
            new("Desktop Computer", "Acer TC-886-ER12 tower", "Computer Equipment", "Computers & Laptops", 1, "PEA Office", ItemCondition.Good, 500m, "DTBDCAA0020190EB99600"),
            new("Computer Keyboard", "Acer KBCR21", "Computer Equipment", "Keyboards", 1, "PEA Office", ItemCondition.Good, 40m, "DKUSB1POHX"),
            new("Computer Mouse", "Acer", "Computer Equipment", "Mice", 1, "PEA Office", ItemCondition.Good, 25m, "DS11211021"),
            new("Air Conditioner", "Hisense, white", "Appliances", "Heating & Cooling", 2, "Storage Room", ItemCondition.Good, 1000m, null),
            new("Modem", "Arris", "Networking", "Routers & Modems", 1, "PEA Office", ItemCondition.Good, 100m, "TM6026/P2/NA"),
            new("Bass Guitar", "Electric bass guitar", "Musical Instruments", "Guitars", 1, "Main Auditorium - Stage", ItemCondition.Good, 600m, "I190121915"),
            new("BBQ Grill", "Black", "Appliances", "Kitchen", 1, "Storage Room", ItemCondition.Good, 450m, null),
            new("Water Heater", "Bradford White M265R8DS-INCWW", "Appliances", "Heating & Cooling", 1, "PEA Office", ItemCondition.Good, 1100m, "HH15437275"),
            new("Bookshelf Cabinet", "Holds library books", "Furniture", "Storage & Cabinets", 1, "Library", ItemCondition.Good, 300m, null),
            new("Equipment Cabinet", "Samson rack cabinet", "Furniture", "Storage & Cabinets", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 300m, null),
            new("Video Camera", "Blackmagic URSA Pro 4K", "Video Equipment", "Cameras", 1, "Technical", ItemCondition.Good, 8000m, null),
            new("Video Camera", "Panasonic", "Video Equipment", "Cameras", 1, "Technical", ItemCondition.Good, 2500m, null),
            new("Video Camera", "JVC", "Video Equipment", "Cameras", 1, "Technical", ItemCondition.Good, 3000m, null),
            new("Camera Lens", "Fujinon 2/3\" 4K 8-128mm 16x", "Video Equipment", "Lenses", 1, "Technical", ItemCondition.Good, 7000m, null),
            new("Mirrorless Camera", "Sony Alpha a7 IV", "Video Equipment", "Cameras", 1, "Technical", ItemCondition.Good, 3800m, null),
            new("Wireless Video Transmitter", "Teradek", "Video Equipment", "Wireless Video & Intercom", 1, "Technical", ItemCondition.Good, 4500m, null),
            new("Wireless Video Transmitter", "Hollyland", "Video Equipment", "Wireless Video & Intercom", 1, "Technical", ItemCondition.Good, 650m, null),
            new("Wireless Intercom System", "Hollyland", "Video Equipment", "Wireless Video & Intercom", 1, "Technical", ItemCondition.Good, 2600m, null),
            new("Multiview Monitor", "Video multiview monitor", "Video Equipment", "Video Monitors", 1, "Technical", ItemCondition.Good, 100m, null),
            new("LED Wall", "Stage LED video wall", "Video Equipment", "LED Walls", 1, "Main Auditorium - Stage", ItemCondition.Good, 0m, null),
            new("Stage Lights", "Stage lighting", "Lighting", "Stage Lights", 1, "Main Auditorium - Stage", ItemCondition.Good, 0m, null),
            new("Projector", "Epson", "Video Equipment", "Projectors & Screens", 1, "Main Auditorium", ItemCondition.Good, 1000m, null),
            new("Projector", "ViewSonic LS740HD", "Video Equipment", "Projectors & Screens", 2, "Main Auditorium", ItemCondition.Good, 1600m, null),
            new("Projector Screen", "Fixed screen", "Video Equipment", "Projectors & Screens", 1, "Main Auditorium", ItemCondition.Good, 400m, null),
            new("Projector Screen", "Roll-up screen", "Video Equipment", "Projectors & Screens", 1, "Children's Auditorium", ItemCondition.Good, 650m, null),
            new("Camera Stand", "Neewer TP37", "Video Equipment", "Camera Stands", 1, "Technical", ItemCondition.Good, 100m, null),
            new("Camera Stand", "Neewer TP7A", "Video Equipment", "Camera Stands", 1, "Technical", ItemCondition.Good, 100m, null),
            new("Camera Stand", "Manfrotto", "Video Equipment", "Camera Stands", 1, "Technical", ItemCondition.Good, 180m, null),
            new("Printer", "Canon TS3320", "Office Equipment", "Printers & Scanners", 1, "PEA Office", ItemCondition.Good, 350m, "KMFR1172"),
            new("Calculator", "Casio HR-150TM", "Office Equipment", "Calculators & Counters", 1, "PEA Office", ItemCondition.Good, 50m, null),
            new("Calculator", "Casio HR-170RC", "Office Equipment", "Calculators & Counters", 1, "PEA Office", ItemCondition.Good, 60m, null),
            new("Leather Chair", "Black with leather cover", "Furniture", "Chairs", 1, "Library", ItemCondition.Good, 150m, null),
            new("Folding Chair", "Black, fold-able", "Furniture", "Chairs", 222, "Children's Auditorium", ItemCondition.Good, 35m, null),
            new("Auditorium Chair", "Red", "Furniture", "Chairs", 142, "Main Auditorium", ItemCondition.Good, 180m, null),
            new("Cushioned Chair", "Red with fabric cover", "Furniture", "Chairs", 47, "Children's Auditorium", ItemCondition.Good, 60m, null),
            new("Firewall", "Cisco", "Networking", "Firewalls", 1, "PEA Office", ItemCondition.Good, 500m, null),
            new("Coat Hanger", "Black", "Furniture", "Storage & Cabinets", 1, "Children's Auditorium", ItemCondition.Good, 50m, null),
            new("Coffee Maker", "Keurig 2.0", "Appliances", "Kitchen", 1, "PLA Office", ItemCondition.Good, 100m, null),
            new("Speaker", "Traynor", "Audio Equipment", "Speakers", 1, "Storage Room", ItemCondition.Good, 800m, null),
            new("Bass Amplifier", "Bass combo amp", "Musical Instruments", "Instrument Amplifiers", 1, "Storage Room", ItemCondition.Good, 1200m, null),
            new("Guitar Amplifier", "Marshall DSL20 combo amp (lead guitar)", "Musical Instruments", "Instrument Amplifiers", 1, "Main Auditorium - Stage", ItemCondition.Good, 600m, null),
            new("Desk Phone", "AT&T", "Office Equipment", "Phones", 1, "PEA Office", ItemCondition.Good, 80m, null),
            new("Desk Phone", "AT&T", "Office Equipment", "Phones", 1, "PLA Office", ItemCondition.Good, 80m, null),
            new("All-in-One Desktop Computer", "With wireless mouse and keyboard", "Computer Equipment", "Computers & Laptops", 1, "Library", ItemCondition.Good, 2500m, "00342-20879-00250-AADEM"),
            new("All-in-One Desktop Computer", "With wireless mouse and keyboard", "Computer Equipment", "Computers & Laptops", 1, "Library", ItemCondition.Good, 2500m, "00342-20879-00128-AAOEM"),
            new("All-in-One Desktop Computer", "With wireless mouse and keyboard", "Computer Equipment", "Computers & Laptops", 1, "Library", ItemCondition.Good, 2500m, "00342-20879-00025-AAOEM"),
            new("All-in-One Desktop Computer", "With wireless mouse and keyboard", "Computer Equipment", "Computers & Laptops", 1, "Library", ItemCondition.Good, 2500m, "00342-20879-00221-AAOEM"),
            new("All-in-One Desktop Computer", "With wireless mouse and keyboard", "Computer Equipment", "Computers & Laptops", 1, "Library", ItemCondition.Good, 2500m, "00342-20879-00023-AADEM"),
            new("Wireless Video Receiver", "Mars 400S Pro", "Video Equipment", "Wireless Video & Intercom", 1, "Technical", ItemCondition.Good, 1500m, "002052RB00B729"),
            new("Wireless Video Receiver", "Teradek", "Video Equipment", "Wireless Video & Intercom", 1, "Technical", ItemCondition.Good, 1000m, null),
            new("Power Distribution Board", "DPDB", "Electrical", "Power Distribution", 1, "Main Auditorium - Stage", ItemCondition.Good, 250m, "UI40201469"),
            new("Power Distribution Board", "DPDB", "Electrical", "Power Distribution", 1, "Main Auditorium - Stage", ItemCondition.Good, 250m, "U200203161"),
            new("Power Distribution Board", "PDB", "Electrical", "Power Distribution", 1, "Main Auditorium - Stage", ItemCondition.Good, 250m, "I4190701508"),
            new("Drum Microphone Kit", "Microphones for the drum set", "Audio Equipment", "Microphones", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 1200m, null),
            new("Drum Set", "6-piece kit with drum chair, 4 Sabian cymbals/crash and Toca jingle", "Musical Instruments", "Drums & Percussion", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 1800m, null),
            new("Drum Set", "5-piece kit", "Musical Instruments", "Drums & Percussion", 1, "Children's Auditorium", ItemCondition.Good, 700m, null),
            new("Electric Fan", "Electric fan", "Appliances", "Heating & Cooling", 1, "Main Auditorium - Stage", ItemCondition.Good, 80m, null),
            new("Fan", "Honeywell HF910C", "Appliances", "Heating & Cooling", 1, "Library", ItemCondition.Good, 100m, null),
            new("Fire Extinguisher", "Red", "Safety Equipment", "Fire & First Aid", 1, "Children's Auditorium", ItemCondition.Good, 100m, null),
            new("Network Hub", "Greenet", "Networking", "Hubs & Adapters", 1, "PEA Office", ItemCondition.Good, 100m, null),
            new("Wired Microphone", "Shure SM58", "Audio Equipment", "Microphones", 4, "Main Auditorium - Stage", ItemCondition.Good, 100m, null),
            new("Wired Microphone", "Shure SM57", "Audio Equipment", "Microphones", 2, "Main Auditorium - Stage", ItemCondition.Good, 100m, null),
            new("Guitar Stand", "For the lead guitar", "Musical Instruments", "Instrument Accessories", 1, "Main Auditorium - Stage", ItemCondition.Good, 60m, null),
            new("Guitar Stand", "For the bass guitar", "Musical Instruments", "Instrument Accessories", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 60m, null),
            new("Musician's Chair", "For the guitarists", "Furniture", "Chairs", 2, "Main Auditorium - Stage Left & Right", ItemCondition.Good, 250m, null),
            new("HDMI Splitter", "HDMI splitter", "Video Equipment", "Video Switchers & Splitters", 1, "PEA Office", ItemCondition.Good, 60m, null),
            new("Headphone Amplifier", "ART HeadAmp6, 6-channel", "Audio Equipment", "In-ear & Headphone Monitoring", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 500m, null),
            new("Space Heater", "Blonare", "Appliances", "Heating & Cooling", 1, "PLA Office", ItemCondition.Good, 100m, null),
            new("Modem", "Hitron CODA-4582", "Networking", "Routers & Modems", 1, "PEA Office", ItemCondition.Good, 150m, null),
            new("Fan", "Honeywell", "Appliances", "Heating & Cooling", 1, "PEA Office", ItemCondition.Good, 80m, null),
            new("Scanner", "HP Scanjet 4370", "Office Equipment", "Printers & Scanners", 1, "PEA Office", ItemCondition.Good, 150m, "CN615A25CP"),
            new("In-Ear Monitor", "Sennheiser XSW IEM (lead guitar)", "Audio Equipment", "In-ear & Headphone Monitoring", 1, "Main Auditorium - Stage", ItemCondition.Good, 650m, "0172101071"),
            new("In-Ear Monitor", "Sennheiser XSW IEM (keyboard)", "Audio Equipment", "In-ear & Headphone Monitoring", 1, "Main Auditorium - Stage", ItemCondition.Good, 650m, "0142100863"),
            new("In-Ear Monitor", "Sennheiser XSW IEM (keyboard)", "Audio Equipment", "In-ear & Headphone Monitoring", 1, "Main Auditorium - Stage", ItemCondition.Good, 650m, "0032101205"),
            new("Internet Router", "Shaw", "Networking", "Routers & Modems", 1, "PLA Office", ItemCondition.Good, 200m, null),
            new("Computer Keyboard", "HP, black", "Computer Equipment", "Keyboards", 1, "Technical", ItemCondition.Good, 50m, "697737-DB1"),
            new("Computer Keyboard", "Black", "Computer Equipment", "Keyboards", 1, "Technical", ItemCondition.Good, 40m, null),
            new("Children's Chair", "16 green, 16 blue, 4 red", "Furniture", "Chairs", 36, "Children's Auditorium", ItemCondition.Good, 30m, null),
            new("Children's Table", "White", "Furniture", "Tables", 14, "Storage Room", ItemCondition.Good, 100m, null),
            new("Conga Drum", "Used with the drum set", "Musical Instruments", "Drums & Percussion", 2, "Main Auditorium - Stage Right", ItemCondition.Good, 700m, null),
            new("Conga Drum", "Brown", "Musical Instruments", "Drums & Percussion", 2, "Storage Room", ItemCondition.Good, 600m, null),
            new("Lead Guitar", "Epiphone electric guitar", "Musical Instruments", "Guitars", 1, "Main Auditorium - Stage", ItemCondition.Good, 600m, null),
            new("Guitar Effects Processor", "Lead guitar effects unit", "Musical Instruments", "Instrument Accessories", 1, "Main Auditorium - Stage", ItemCondition.Good, 300m, "R2N7811"),
            new("Guitar Synthesizer", "Lead guitar, Marshall", "Musical Instruments", "Instrument Accessories", 1, "Main Auditorium - Stage", ItemCondition.Good, 500m, "VOLL5EE9AC"),
            new("Computer Monitor", "LG 3260TM", "Computer Equipment", "Monitors", 1, "PEA Office", ItemCondition.Good, 500m, "910NTLEA0616"),
            new("Stage Light Set", "4 lights on one stand", "Lighting", "Stage Lights", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 500m, null),
            new("Long Table", "White", "Furniture", "Tables", 20, "Storage Room", ItemCondition.Good, 180m, null),
            new("Pulpit", "Black metal", "Furniture", "Pulpits & Lecterns", 1, "Storage Room", ItemCondition.Good, 400m, null),
            new("Microphone Stand", "For the bass guitarist's talkback mic", "Audio Equipment", "Stands", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 70m, null),
            new("Microphone Stand", "2 for vocalists, 1 for the lead guitarist", "Audio Equipment", "Stands", 3, "Main Auditorium - Stage", ItemCondition.Good, 70m, null),
            new("Stage Box", "Digital stage box", "Audio Equipment", "Mixers & Stage Boxes", 1, "Not recorded", ItemCondition.Good, 2000m, null),
            new("Mixing Console", "Behringer WING", "Audio Equipment", "Mixers & Stage Boxes", 1, "Technical", ItemCondition.Good, 4700m, null),
            new("Gaming Laptop", "Acer", "Computer Equipment", "Computers & Laptops", 1, "Technical", ItemCondition.Good, 2500m, null),
            new("Desktop Computer", "Dell XPS 8950", "Computer Equipment", "Computers & Laptops", 1, "Technical", ItemCondition.Good, 4000m, null),
            new("Desktop Computer", "HP", "Computer Equipment", "Computers & Laptops", 1, "Technical", ItemCondition.Good, 1200m, null),
            new("Computer Monitor", "Samsung", "Computer Equipment", "Monitors", 1, "Technical", ItemCondition.Good, 250m, "4PMFH7BR203444W"),
            new("Computer Monitor", "Samsung Thunderbolt", "Computer Equipment", "Monitors", 1, "Technical", ItemCondition.Good, 650m, "CWSSH4ZTA00504L"),
            new("Computer Monitor", "Dell", "Computer Equipment", "Monitors", 1, "Technical", ItemCondition.Good, 100m, "CN-01C8RN"),
            new("Power Bar", "Noma", "Electrical", "Extensions & Power Bars", 1, "PEA Office", ItemCondition.Good, 50m, null),
            new("Note Counter", "RBC 3200-CA", "Office Equipment", "Calculators & Counters", 1, "PEA Office", ItemCondition.Good, 300m, "K1610LC12924"),
            new("PoE Adapter", "Phihong POE3IU-1AT", "Networking", "Hubs & Adapters", 1, "PEA Office", ItemCondition.Good, 40m, null),
            new("Piano", "Black", "Musical Instruments", "Pianos & Keyboards", 1, "Children's Auditorium", ItemCondition.Good, 1000m, null),
            new("POS Machine", "Clover", "Office Equipment", "Point of Sale", 2, "PLA Office", ItemCondition.Good, 500m, null),
            new("Printer", "HP LaserJet Pro", "Office Equipment", "Printers & Scanners", 1, "Library", ItemCondition.Good, 600m, "CNCRQ8TBWC"),
            new("Printer", "Canon G4210", "Office Equipment", "Printers & Scanners", 1, "PLA Office", ItemCondition.Good, 250m, null),
            new("Audio Snake Cable", "Audio extension cable (snake)", "Audio Equipment", "Cables & Snakes", 1, "Main Auditorium - Stage", ItemCondition.Good, 500m, null),
            new("Wireless Microphone", "Shure dual", "Audio Equipment", "Wireless Microphones", 2, "Main Auditorium - Stage Right", ItemCondition.Good, 800m, null),
            new("Wireless Microphone", "Shure dual", "Audio Equipment", "Wireless Microphones", 1, "Children's Auditorium", ItemCondition.Good, 800m, null),
            new("Wireless Microphone", "Shure GLXD24+", "Audio Equipment", "Wireless Microphones", 2, "Main Auditorium - Stage Right", ItemCondition.Good, 650m, null),
            new("Wireless Microphone", "Shure GLX4D", "Audio Equipment", "Wireless Microphones", 4, "Main Auditorium - Stage Right", ItemCondition.Good, 400m, null),
            new("Wireless Microphone", "Shure BLX4R", "Audio Equipment", "Wireless Microphones", 2, "Main Auditorium - Stage Right", ItemCondition.Good, 350m, null),
            new("Wireless Microphone", "Shure BLX4", "Audio Equipment", "Wireless Microphones", 1, "Children's Auditorium", ItemCondition.Good, 250m, null),
            new("Wireless Microphone", "Line 6 XD-V55", "Audio Equipment", "Wireless Microphones", 1, "Children's Auditorium", ItemCondition.Good, 600m, null),
            new("Wireless Microphone", "Line 6 XD-V35", "Audio Equipment", "Wireless Microphones", 1, "Children's Auditorium", ItemCondition.Good, 400m, null),
            new("Wireless Lavalier Microphone", "Sennheiser lavalier system", "Audio Equipment", "Wireless Microphones", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 900m, null),
            new("Wireless Microphone", "Sennheiser G4", "Audio Equipment", "Wireless Microphones", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 900m, null),
            new("Mini Fridge", "Darby", "Appliances", "Kitchen", 1, "PLA Office", ItemCondition.Good, 700m, null),
            new("Short Table", "White", "Furniture", "Tables", 5, "Storage Room", ItemCondition.Good, 150m, null),
            new("Wall Speaker", "Black, top left corner", "Audio Equipment", "Speakers", 1, "Children's Auditorium", ItemCondition.Good, 250m, null),
            new("Front-of-House Speaker", "Parasource PS10P", "Audio Equipment", "Speakers", 2, "Main Auditorium - Stage", ItemCondition.Good, 1300m, null),
            new("Speaker", "Parasource PS10P", "Audio Equipment", "Speakers", 1, "Main Auditorium - Stage Right", ItemCondition.Good, 1300m, "UD2140007104546"),
            new("Speaker", "Parasource PS10P", "Audio Equipment", "Speakers", 1, "Main Auditorium - Stage Left", ItemCondition.Good, 1300m, null),
            new("Speaker", "Parasource PS10P (spare)", "Audio Equipment", "Speakers", 2, "Storage Room", ItemCondition.Good, 1300m, null),
            new("Standing Fan", "Seville", "Appliances", "Heating & Cooling", 1, "PLA Office", ItemCondition.Good, 100m, null),
            new("Subwoofer", "Parasource PS15S", "Audio Equipment", "Speakers", 2, "Main Auditorium - Stage", ItemCondition.Good, 1900m, null),
            new("Video Switcher", "Blackmagic Design ATEM Television Studio HD", "Video Equipment", "Video Switchers & Splitters", 1, "Technical", ItemCondition.Good, 950m, "7064141"),
            new("Television", "LG 55\"", "Video Equipment", "Televisions", 1, "Main Auditorium - Stage", ItemCondition.Good, 800m, null),
            new("Television", "Hisense", "Video Equipment", "Televisions", 1, "Library", ItemCondition.Good, 700m, "40G111101H01380"),
            new("Television", "LG 42\"", "Video Equipment", "Televisions", 1, "PLA Office", ItemCondition.Good, 500m, null),
            new("Television", "Dolby Audio, on the altar floor", "Video Equipment", "Televisions", 1, "Main Auditorium - Stage", ItemCondition.Good, 700m, "P1086441N001495"),
            new("Television", "TCL", "Video Equipment", "Televisions", 1, "Main Auditorium - Stage", ItemCondition.Good, 700m, null),
            new("Television", "JVC", "Video Equipment", "Televisions", 1, "Library", ItemCondition.Good, 500m, null),
            new("Vacuum Cleaner", "Vacuum cleaner", "Appliances", "Cleaning", 1, "Storage Room", ItemCondition.Good, 180m, null),
            new("Vacuum Cleaner", "Purple", "Appliances", "Cleaning", 1, "Storage Room", ItemCondition.Good, 180m, "21267103CJB"),
            new("Vacuum Cleaner", "Vacuum cleaner", "Appliances", "Cleaning", 1, "Storage Room", ItemCondition.Good, 180m, null),
            new("Wall Clock", "White", "Furniture", "Decor & Fixtures", 1, "Children's Auditorium", ItemCondition.Good, 40m, null),
            new("Water Dispenser", "Black", "Appliances", "Kitchen", 1, "Children's Auditorium", ItemCondition.Good, 180m, null),
            new("Yamaha Keyboard", "PSR-SX900 arranger, with Yorkville AFP7 pedal", "Musical Instruments", "Pianos & Keyboards", 1, "Main Auditorium - Stage", ItemCondition.Good, 2200m, "UCBL01044"),
            new("Yamaha Keyboard", "MODX8 synthesizer, with Yamaha FC4A pedal", "Musical Instruments", "Pianos & Keyboards", 1, "Main Auditorium - Stage", ItemCondition.Good, 2500m, "CANBY01045"),
            new("LED Stage Light System", "Yorkville LP-LED4X four-head LED lighting system", "Lighting", "Stage Lights", 2, "Main Auditorium - Stage", ItemCondition.Good, 1500m, null),
        ];

        /// <summary>
        /// Creates any missing categories and sub-categories from <see cref="Taxonomy"/> and
        /// returns every sub-category keyed by (category, sub-category) name. Does not save.
        /// </summary>
        public static async Task<Dictionary<(string, string), InventorySubCategory>> EnsureTaxonomyAsync(ChurchPortalDbContext context)
        {
            var existing = await context.InventoryCategories
                .Include(c => c.SubCategories)
                .Where(c => !c.IsDeleted)
                .ToListAsync();

            var result = new Dictionary<(string, string), InventorySubCategory>();
            var categoryOrder = existing.Count == 0 ? 0 : existing.Max(c => c.SortOrder) + 1;

            foreach (var (categoryName, subNames) in Taxonomy)
            {
                var normalized = NameNormalizer.Normalize(categoryName);
                var category = existing.FirstOrDefault(c => c.NormalizedName == normalized);
                if (category == null)
                {
                    category = new InventoryCategory
                    {
                        Name = categoryName,
                        NormalizedName = normalized,
                        SortOrder = categoryOrder++
                    };
                    context.InventoryCategories.Add(category);
                    existing.Add(category);
                }
                else if (!category.IsActive)
                {
                    category.IsActive = true;
                }

                var subOrder = category.SubCategories.Count == 0 ? 0 : category.SubCategories.Max(s => s.SortOrder) + 1;
                foreach (var subName in subNames)
                {
                    var subNormalized = NameNormalizer.Normalize(subName);
                    var sub = category.SubCategories.FirstOrDefault(s => !s.IsDeleted && s.NormalizedName == subNormalized);
                    if (sub == null)
                    {
                        sub = new InventorySubCategory
                        {
                            CategoryId = category.Id,
                            Name = subName,
                            NormalizedName = subNormalized,
                            SortOrder = subOrder++
                        };
                        // Add explicitly: the id is already set, so if it were only added to the
                        // category's list EF would take it for an existing row and try to update it.
                        context.InventorySubCategories.Add(sub);
                        category.SubCategories.Add(sub);
                    }
                    else if (!sub.IsActive)
                    {
                        sub.IsActive = true;
                    }

                    result[(categoryName, subName)] = sub;
                }
            }

            return result;
        }

        /// <summary>A new inventory item for a catalogue record.</summary>
        public static InventoryItem ToItem(CatalogRecord record, InventorySubCategory sub) => new()
        {
            ItemName = record.ItemName,
            Description = record.Description,
            Category = record.Category,
            SubCategoryId = sub.Id,
            SubCategory = sub,
            Quantity = record.Quantity,
            Location = record.Location,
            Condition = record.Condition,
            PurchaseDate = DefaultPurchaseDate,
            Value = record.Value,
            SerialNumber = record.SerialNumber,
            Custodian = DefaultCustodian,
            LastVerifiedDate = null
        };
    }
}
