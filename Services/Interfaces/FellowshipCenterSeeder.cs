namespace ChurchPortal.Services.Interfaces;
using ChurchPortal.DataContext;
using global::ChurchPortal.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

/// <summary>
/// One-time import of the House Fellowship locations list ("House_Fellowship_Locations.docx",
/// December 2026). It runs once (an audit-log marker records it), so later edits made in the
/// portal are never overwritten.
///
/// Each address is matched to an existing centre by its house number and street, so centres that
/// already have attendance keep their id, name and history. Addresses with no match become new
/// centres. Existing centres that are not on the list are switched off (archived): they stay in
/// the reports with all their history, but are not assigned officers or expected to submit.
/// </summary>
public static class FellowshipCenterSeeder
{
    private const string MarkerEntity = "FellowshipCenterImport";
    private const string MarkerAction = "Import 2026-12-17";

    /// <param name="Keys">Normalised fragments (letters and digits only) that identify an existing centre at this address.</param>
    private sealed record Location(string Address, string Area, string Contact, string[] Keys);

    private static readonly Location[] Locations =
    {
        new("216 Shady Shores Drive West", "Dugald Road", "204 962 6915", new[] { "216SHADYSHORES" }),
        new("58 Attridge Lane", "Rivergrove", "431 279 0028", new[] { "58ATTRIDGE", "ATTRIDGE" }),
        new("Unit 111, 365 Thames Avenue", "Chalmers (Elmwood)", "204 333 0022", new[] { "365THAMES" }),
        new("63 Stoneknife Crescent", "Sage Creek", "613 462 1751", new[] { "63STONEKNIFE" }),
        new("406 Munroe Avenue", "Chalmers (Elmwood)", "204 952 2537", new[] { "406MUNROE" }),
        new("131 Le Maire Street", "Parc La Salle (St. Norbert)", "204 298 3876", new[] { "131LEMAIRE", "131LEMARIE" }),
        new("174 Eau-Claire Drive", "Fraipont", "204 290 3141", new[] { "174EAUCLAIRE" }),
        new("22 Beddington Street", "Bridgwater Forest", "204 294 7215", new[] { "22BEDDINGTON" }),
        new("223 Larsen Avenue", "Chalmers (Elmwood)", "204 869 8794", new[] { "223LARSEN" }),
        new("28 Dr. Michael K. Grace Lane", "Peguis/Transcona", "204 930 7377", new[] { "28DRMICHAEL" }),
        new("152 Larry Vickar Drive West", "Peguis/Transcona", "825 365 3740", new[] { "152LARRYVICKAR" }),
        new("120 Ken Butchart Crescent", "Devonshire Park (Peguis)", "431 277 6585", new[] { "120KENBUTCHART" }),
        new("43 Chestnut Cove, West St. Paul", "West St. Paul", "204 588 6850", new[] { "43CHESTNUT" }),
        new("Unit 608, 115 Niakwa Road", "Alpine Place (St. Vital)", "204 228 3565", new[] { "115NIAKWA" }),
        new("269 Devon Avenue", "Rossmere-A (North Kildonan)", "431 668 1661", new[] { "269DEVON" }),
        new("804 Wayoata Street", "Kildare-Redonda (Transcona)", "204 590 5298", new[] { "804WAYOATA" }),
        new("184 Bill Dance Drive", "Peguis/Transcona", "204 297 9062", new[] { "184BILLDANCE" }),
    };

    public static async Task SeedAsync(ChurchPortalDbContext context, ILogger logger)
    {
        if (await context.AuditLogs.AnyAsync(a => a.EntityName == MarkerEntity && a.Action == MarkerAction))
        {
            return;
        }

        var existing = await context.FellowshipCenters
            .Where(c => !c.IsDeleted)
            .ToListAsync();

        // Prefer the centre with the most attendance when two share an address (e.g. Attridge Lane).
        var recordCounts = await context.FellowshipAttendances
            .Where(a => !a.IsDeleted)
            .GroupBy(a => a.FellowshipCenterId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var used = new HashSet<Guid>();
        var matched = 0;
        var added = 0;

        foreach (var location in Locations)
        {
            var match = existing
                .Where(c => !used.Contains(c.Id) && location.Keys.Any(key =>
                    Normalize(c.Location).Contains(key) || Normalize(c.CenterName).Contains(key)))
                .OrderByDescending(c => recordCounts.TryGetValue(c.Id, out var n) ? n : 0)
                .ThenBy(c => c.CreatedDate)
                .FirstOrDefault();

            if (match != null)
            {
                used.Add(match.Id);
                matched++;

                // Keep a real name ("House of Praise"); replace one that was only the old address.
                if (LooksLikeAddress(match.CenterName))
                {
                    match.CenterName = UniqueName(location.Address, existing, match.Id);
                }

                match.Location = location.Address;
                if (match.OfficerUserId == null)
                {
                    match.LeaderName = FellowshipRoles.UnlinkedLeader;
                }
                match.Area = location.Area;
                match.ContactPhone = location.Contact;
                match.IsArchived = false;
            }
            else
            {
                var center = new FellowshipCenter
                {
                    CenterName = UniqueName(location.Address, existing, null),
                    LeaderName = FellowshipRoles.UnlinkedLeader,
                    Location = location.Address,
                    Area = location.Area,
                    ContactPhone = location.Contact
                };
                context.FellowshipCenters.Add(center);
                existing.Add(center);
                used.Add(center.Id);
                added++;
            }
        }

        var archived = 0;
        foreach (var center in existing.Where(c => !used.Contains(c.Id) && !c.IsArchived))
        {
            center.IsArchived = true;
            center.OfficerUserId = null;
            center.OfficerAssignedDate = null;
            center.LeaderName = FellowshipRoles.UnlinkedLeader;
            archived++;
        }

        context.AuditLogs.Add(new AuditLog
        {
            EntityName = MarkerEntity,
            EntityId = Guid.Empty,
            Action = MarkerAction,
            UserId = Guid.Empty,
            Details = $"House Fellowship locations imported: {matched} matched, {added} added, {archived} switched off."
        });

        await context.SaveChangesAsync();
        logger.LogInformation(
            "House Fellowship locations imported: {Matched} matched, {Added} added, {Archived} switched off.",
            matched, added, archived);
    }

    private static bool LooksLikeAddress(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length > 0 && (char.IsDigit(trimmed[0]) || trimmed.StartsWith("Unit", StringComparison.OrdinalIgnoreCase));
    }

    private static string UniqueName(string wanted, List<FellowshipCenter> centers, Guid? self)
    {
        var name = wanted;
        for (var n = 2; centers.Any(c => c.Id != self && string.Equals(c.CenterName, name, StringComparison.OrdinalIgnoreCase)); n++)
        {
            name = $"{wanted} ({n})";
        }

        return name;
    }

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : string.Concat(value.ToUpperInvariant().Where(char.IsLetterOrDigit));
}
