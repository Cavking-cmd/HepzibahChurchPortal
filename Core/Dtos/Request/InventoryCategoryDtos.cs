namespace ChurchPortal.Core.Dtos.Request
{
    public class InventorySubCategoryDto
    {
        public Guid Id { get; set; }
        public Guid CategoryId { get; set; }
        public required string Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Inventory records filed here (not units).</summary>
        public int ItemCount { get; set; }
    }

    public class InventoryCategoryDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
        public List<InventorySubCategoryDto> SubCategories { get; set; } = [];
    }

    public class SaveInventoryCategoryModel
    {
        public required string Name { get; set; }
        /// <summary>Optional 2–5 letter code for asset tags (e.g. FUR). Made from the name when empty.</summary>
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }

    public class SaveInventorySubCategoryModel
    {
        public Guid CategoryId { get; set; }
        public required string Name { get; set; }
        /// <summary>Optional 2–5 letter code for asset tags (e.g. CHR). Made from the name when empty.</summary>
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Changes how many units a record covers: positive when more were bought or found,
    /// negative when some were disposed of, lost or moved out.
    /// </summary>
    public class AdjustInventoryQuantityModel
    {
        public int Change { get; set; }
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Combines duplicate records into one: the kept record's quantity becomes the sum and
    /// the others are removed (soft-deleted, so they stay in the audit history).
    /// </summary>
    public class MergeInventoryItemsModel
    {
        public Guid KeepId { get; set; }
        public List<Guid> MergeIds { get; set; } = [];
    }

    /// <summary>Files several inventory records under one sub-category at once.</summary>
    public class MoveInventoryItemsModel
    {
        public List<Guid> ItemIds { get; set; } = [];
        public Guid SubCategoryId { get; set; }
    }
}
