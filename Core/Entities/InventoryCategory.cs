namespace ChurchPortal.Core.Entities
{
    /// <summary>
    /// Top-level inventory group, e.g. "Furniture" or "Sound &amp; Media".
    /// Never deleted while it has sub-categories in use; deactivate it instead.
    /// </summary>
    public class InventoryCategory : BaseEntity
    {
        public required string Name { get; set; }
        /// <summary>Short code used in asset tags, e.g. FUR (category) or CHR (sub-category). See InventoryTagger.</summary>
        public string? Code { get; set; }
        /// <summary>Lower-case, single-spaced copy of Name used for duplicate checks.</summary>
        public required string NormalizedName { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public ICollection<InventorySubCategory> SubCategories { get; set; } = new List<InventorySubCategory>();
    }

    /// <summary>
    /// A kind of thing inside a category, e.g. "Chairs" under Furniture. Inventory items are
    /// filed under a sub-category so like items are grouped and counted together.
    /// </summary>
    public class InventorySubCategory : BaseEntity
    {
        public Guid CategoryId { get; set; }
        public InventoryCategory? Category { get; set; }

        public required string Name { get; set; }
        /// <summary>Short code used in asset tags, e.g. FUR (category) or CHR (sub-category). See InventoryTagger.</summary>
        public string? Code { get; set; }
        public required string NormalizedName { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
    }
}
