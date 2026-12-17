namespace ChurchPortal.Services.Interfaces;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Loads <see cref="InventoryCatalog"/> into the database once per catalogue version.
/// The first time the server starts with a new <see cref="InventoryCatalog.Version"/>, every current
/// inventory item is removed (soft-deleted, so the audit history keeps them) and the catalogue is
/// added in their place, already filed under categories and sub-categories. A marker in the audit
/// log records that it was done, so it never runs again for the same version and edits made in the
/// app afterwards are kept.
/// </summary>
public static class InventorySeeder
{
    private const string MarkerEntity = "InventoryCatalog";
    private static string MarkerAction => $"Import {InventoryCatalog.Version}";

    public static async Task SeedAsync(ChurchPortalDbContext context)
    {
        var marker = MarkerAction;
        if (await context.AuditLogs.AnyAsync(a => a.EntityName == MarkerEntity && a.Action == marker))
        {
            return;
        }

        var subs = await InventoryCatalog.EnsureTaxonomyAsync(context);

        var current = await context.InventoryItems.Where(i => !i.IsDeleted).ToListAsync();
        foreach (var item in current)
        {
            item.IsDeleted = true;
        }

        var units = 0;
        foreach (var record in InventoryCatalog.Records)
        {
            context.InventoryItems.Add(InventoryCatalog.ToItem(record, subs[(record.Category, record.SubCategory)]));
            units += record.Quantity;
        }

        context.AuditLogs.Add(new AuditLog
        {
            EntityName = MarkerEntity,
            EntityId = Guid.Empty,
            Action = marker,
            UserId = Guid.Empty,
            Details = $"Inventory replaced from the {InventoryCatalog.Version} list: {current.Count} previous record(s) removed, " +
                      $"{InventoryCatalog.Records.Length} records ({units} units) added."
        });

        // One save, so the old inventory is only removed if the new one is added.
        await context.SaveChangesAsync();
    }
}
