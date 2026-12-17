using ChurchPortal.Core.Entities;

namespace ChurchPortal.Core.Dtos.Request
{
    public class InventoryItemDto
    {
        public Guid Id { get; set; }
        public required string ItemName { get; set; }
        /// <summary>Category name (or the old typed text for items not sorted yet).</summary>
        public required string Category { get; set; }
        public Guid? CategoryId { get; set; }
        public Guid? SubCategoryId { get; set; }
        public string? SubCategory { get; set; }
        /// <summary>Number of units. Value is per unit.</summary>
        public int Quantity { get; set; }
        public required string Location { get; set; }
        public ItemCondition Condition { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Value { get; set; }
        public required string Description { get; set; }
        public DateTime? LastVerifiedDate { get; set; }
        public string? SerialNumber { get; set; }
        /// <summary>Church asset tag, e.g. HPZ-FUR-CHR-001. Set by the server.</summary>
        public string? AssetTag { get; set; }
        public required string Custodian { get; set; }
    }

    public class CreateInventoryItemRequestModel
    {
        public required string ItemName { get; set; }
        /// <summary>Where to file the item. Required; the category name is taken from it.</summary>
        public Guid? SubCategoryId { get; set; }
        /// <summary>Ignored when SubCategoryId is set. Kept so older clients don't break.</summary>
        public string? Category { get; set; }
        public int Quantity { get; set; }
        public required string Location { get; set; }
        public ItemCondition Condition { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Value { get; set; }
        public required string Description { get; set; }
        public DateTime? LastVerifiedDate { get; set; }
        public string? SerialNumber { get; set; }
        public required string Custodian { get; set; }
    }

    public class UpdateInventoryItemModel
    {
        public required Guid Id { get; set; }
        public required string ItemName { get; set; }
        /// <summary>Where to file the item. Required; the category name is taken from it.</summary>
        public Guid? SubCategoryId { get; set; }
        /// <summary>Ignored when SubCategoryId is set. Kept so older clients don't break.</summary>
        public string? Category { get; set; }
        public int Quantity { get; set; }
        public required string Location { get; set; }
        public ItemCondition Condition { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Value { get; set; }
        public required string Description { get; set; }
        public required string Custodian { get; set; }
        public DateTime? LastVerifiedDate { get; set; }
        public string? SerialNumber { get; set; }
    }
}
