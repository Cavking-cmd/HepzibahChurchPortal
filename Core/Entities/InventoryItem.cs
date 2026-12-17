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
        /// Church asset tag built from the item's group, e.g. HPZ-FUR-CHR-001. Given automatically;
        /// changes if the item is moved to another sub-category. See InventoryTagger.
        /// </summary>
        public string? AssetTag { get; set; }
        public required string Description { get; set; }
        public DateTime? LastVerifiedDate { get; set; }
        public required string Custodian { get; set; }
    }
}
