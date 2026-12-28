namespace ChurchPortal.Core.Entities
{
    public enum ItemCondition
    {
        Good,
        NeedsRepair,
        Replace
    }

    public class InventoryItem : BaseEntity
    {
        public required string ItemName { get; set; }

        /// <summary>
        /// Category name. Kept in step with the sub-category's category so reports keep
        /// working; for items not sorted yet it holds the text typed before categories existed.
        /// </summary>
        public required string Category { get; set; }

        /// <summary>Where the item is filed, e.g. Furniture → Chairs. Null until an older item is sorted.</summary>
        public Guid? SubCategoryId { get; set; }
        public InventorySubCategory? SubCategory { get; set; }

        /// <summary>Number of units this record covers. Value is per unit.</summary>
        public int Quantity { get; set; }
        public required string Location { get; set; }
        public ItemCondition Condition { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Value { get; set; }
        public string? SerialNumber { get; set; }

        /// <summary>
        /// Summary of the record's church serial numbers, e.g. "HPZ/FUR/CHR/AUD 001-142" for 142 chairs
        /// in the Auditorium. Kept up to date automatically from the units; see InventorySerials.
        /// </summary>
        public string? AssetTag { get; set; }

        /// <summary>Each unit with its own serial number (one per item counted in Quantity).</summary>
        public ICollection<InventoryUnit> Units { get; set; } = new List<InventoryUnit>();
        public required string Description { get; set; }
        public DateTime? LastVerifiedDate { get; set; }
        public required string Custodian { get; set; }
    }
}
