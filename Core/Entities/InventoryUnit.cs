namespace ChurchPortal.Core.Entities
{
    /// <summary>
    /// One physical unit of an inventory record, with its own church serial number, e.g.
    /// <c>HPZ/FUR/CHR/AUD 001</c> = Hepzibah, Furniture, Chairs, Auditorium, chair number 1.
    /// A record of 142 chairs has 142 units (001 to 142). Units are never hard-deleted: a unit
    /// taken off (quantity lowered, item moved or deleted) is marked deleted and its number is
    /// never given out again in that group. See InventorySerials.
    /// </summary>
    public class InventoryUnit : BaseEntity
    {
        public Guid InventoryItemId { get; set; }
        public InventoryItem? InventoryItem { get; set; }

        /// <summary>The group part of the serial, e.g. HPZ/FUR/CHR/AUD.</summary>
        public required string Prefix { get; set; }

        /// <summary>The unit's number within its group (1, 2, 3 ...).</summary>
        public int Number { get; set; }

        /// <summary>The full serial number, e.g. HPZ/FUR/CHR/AUD 001.</summary>
        public required string SerialNumber { get; set; }

        public DateTime? RetiredDate { get; set; }
    }

    /// <summary>
    /// A place inventory is kept, with the short code used in serial numbers, e.g.
    /// Auditorium = AUD. Created automatically the first time a location is typed on an item;
    /// the code can be changed afterwards.
    /// </summary>
    public class InventoryLocation : BaseEntity
    {
        public required string Name { get; set; }

        /// <summary>Upper-case, single-spaced copy of Name, used to match items to their location.</summary>
        public required string NormalizedName { get; set; }

        public required string Code { get; set; }

        public DateTime? UpdatedDate { get; set; }
    }
}
