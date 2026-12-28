using ChurchPortal.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.DataContext
{
    public class ChurchPortalDbContext : DbContext
    {
        public ChurchPortalDbContext(DbContextOptions<ChurchPortalDbContext> options) : base(options)
        { }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }

        public DbSet<Service> Services { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<FellowshipCenter> FellowshipCenters { get; set; }
        public DbSet<FellowshipAttendance> FellowshipAttendances { get; set; }
        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<UserCredential> UserCredentials { get; set; }
        public DbSet<ReimbursementRequest> ReimbursementRequests { get; set; }
        public DbSet<ReimbursementItem> ReimbursementItems { get; set; }
        public DbSet<ReimbursementReceipt> ReimbursementReceipts { get; set; }
        public DbSet<ReimbursementHistory> ReimbursementHistories { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Pastor> Pastors { get; set; }
        public DbSet<InventoryCategory> InventoryCategories { get; set; }
        public DbSet<InventorySubCategory> InventorySubCategories { get; set; }
        public DbSet<InventoryUnit> InventoryUnits { get; set; }
        public DbSet<InventoryLocation> InventoryLocations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserCredential>().HasIndex(c => c.CredentialId).IsUnique();

            modelBuilder.Entity<ReimbursementRequest>(entity =>
            {
                entity.HasIndex(r => r.RequestNumber).IsUnique();
                entity.HasIndex(r => r.PayeeUserId);
                entity.HasIndex(r => r.Status);
                entity.HasIndex(r => r.DepartmentId);
                entity.HasIndex(r => r.PaymentDate);
                entity.HasIndex(r => r.SubmittedDate);
                entity.Property(r => r.ApprovedAmount).HasPrecision(18, 2);
                entity.Property(r => r.Version).IsRowVersion();
                // Every request belongs to the user who submitted it. Users are soft-deleted,
                // so Restrict only stops a hard delete of someone who still has requests.
                entity.HasOne(r => r.PayeeUser)
                    .WithMany(u => u.Reimbursements)
                    .HasForeignKey(r => r.PayeeUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(r => r.DepartmentRecord)
                    .WithMany(d => d.Reimbursements)
                    .HasForeignKey(r => r.DepartmentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.Property(r => r.Subtotal).HasPrecision(18, 2);
                entity.Property(r => r.Gst).HasPrecision(18, 2);
                entity.Property(r => r.Pst).HasPrecision(18, 2);
                entity.Property(r => r.Hst).HasPrecision(18, 2);
                entity.Property(r => r.TotalAmount).HasPrecision(18, 2);
                entity.Property(r => r.AmountPaid).HasPrecision(18, 2);
                entity.HasMany(r => r.Items).WithOne(i => i.ReimbursementRequest).HasForeignKey(i => i.ReimbursementRequestId).OnDelete(DeleteBehavior.Cascade);
                entity.HasMany(r => r.Receipts).WithOne(x => x.ReimbursementRequest).HasForeignKey(x => x.ReimbursementRequestId).OnDelete(DeleteBehavior.Cascade);
                entity.HasMany(r => r.History).WithOne(h => h.ReimbursementRequest).HasForeignKey(h => h.ReimbursementRequestId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ReimbursementItem>(entity =>
            {
                entity.HasIndex(i => i.VerificationStatus);
                entity.HasIndex(i => i.SubCategoryId);
                entity.HasOne(i => i.SubCategory)
                    .WithMany()
                    .HasForeignKey(i => i.SubCategoryId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(i => i.Quantity).HasDefaultValue(1);
                entity.Property(i => i.Location).HasMaxLength(150);
                // Inventory rows are soft-deleted, so this only matters for a hard delete.
                entity.HasOne(i => i.InventoryItem)
                    .WithMany()
                    .HasForeignKey(i => i.InventoryItemId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(i => i.Subtotal).HasPrecision(18, 2);
                entity.Property(i => i.Gst).HasPrecision(18, 2);
                entity.Property(i => i.Pst).HasPrecision(18, 2);
                entity.Property(i => i.Hst).HasPrecision(18, 2);
                entity.Property(i => i.Total).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasIndex(n => n.UserId);
            });

            modelBuilder.Entity<ReimbursementHistory>(entity =>
            {
                entity.HasIndex(h => new { h.ReimbursementRequestId, h.Timestamp });
            });

            modelBuilder.Entity<Department>(entity =>
            {
                entity.Property(d => d.Name).HasMaxLength(120).IsRequired();
                entity.Property(d => d.NormalizedName).HasMaxLength(120).IsRequired();
                entity.HasIndex(d => d.NormalizedName).IsUnique();
                entity.Property(d => d.AnnualBudget).HasPrecision(18, 2);
                entity.Property(d => d.MonthlyBudget).HasPrecision(18, 2);
                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Departments_AnnualBudget_NonNegative", "\"AnnualBudget\" >= 0");
                    t.HasCheckConstraint("CK_Departments_MonthlyBudget_NonNegative", "\"MonthlyBudget\" IS NULL OR \"MonthlyBudget\" >= 0");
                });
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(u => u.ETransferEmail).HasMaxLength(254);
            });

            modelBuilder.Entity<ReimbursementRequest>(entity =>
            {
                entity.Property(r => r.ETransferEmail).HasMaxLength(254);
            });

            modelBuilder.Entity<InventoryCategory>(entity =>
            {
                entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
                entity.Property(c => c.NormalizedName).HasMaxLength(100).IsRequired();
                entity.Property(c => c.Description).HasMaxLength(300);
                entity.HasIndex(c => c.NormalizedName).IsUnique();
                entity.Property(c => c.Code).HasMaxLength(8);
                entity.HasIndex(c => c.Code).IsUnique();
            });

            modelBuilder.Entity<InventorySubCategory>(entity =>
            {
                entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
                entity.Property(s => s.NormalizedName).HasMaxLength(100).IsRequired();
                entity.Property(s => s.Description).HasMaxLength(300);
                // "Chairs" can exist once per category.
                entity.HasIndex(s => new { s.CategoryId, s.NormalizedName }).IsUnique();
                entity.Property(s => s.Code).HasMaxLength(8);
                entity.HasIndex(s => new { s.CategoryId, s.Code }).IsUnique();
                entity.HasOne(s => s.Category)
                    .WithMany(c => c.SubCategories)
                    .HasForeignKey(s => s.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.HasIndex(i => i.SubCategoryId);
                // A summary of the unit serials (e.g. "HPZ/FUR/CHR/AUD 001-142"); the units hold the real numbers.
                entity.Property(i => i.AssetTag).HasMaxLength(200);
                entity.HasIndex(i => i.AssetTag);
                entity.HasOne(i => i.SubCategory)
                    .WithMany(s => s.Items)
                    .HasForeignKey(i => i.SubCategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<InventoryUnit>(entity =>
            {
                entity.Property(u => u.Prefix).HasMaxLength(40).IsRequired();
                entity.Property(u => u.SerialNumber).HasMaxLength(50).IsRequired();
                entity.HasIndex(u => new { u.Prefix, u.Number });
                entity.HasIndex(u => u.SerialNumber);
                entity.HasIndex(u => u.InventoryItemId);
                entity.HasOne(u => u.InventoryItem)
                    .WithMany(i => i.Units)
                    .HasForeignKey(u => u.InventoryItemId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InventoryLocation>(entity =>
            {
                entity.Property(l => l.Name).HasMaxLength(150).IsRequired();
                entity.Property(l => l.NormalizedName).HasMaxLength(150).IsRequired();
                entity.Property(l => l.Code).HasMaxLength(8).IsRequired();
                entity.HasIndex(l => l.NormalizedName).IsUnique();
                entity.HasIndex(l => l.Code).IsUnique();
            });

            modelBuilder.Entity<FellowshipCenter>(entity =>
            {
                entity.Property(c => c.Area).HasMaxLength(120);
                entity.Property(c => c.ContactPhone).HasMaxLength(40);
                // One officer per centre and one centre per officer. Deleted centres free their officer.
                entity.HasIndex(c => c.OfficerUserId)
                    .IsUnique()
                    .HasFilter("\"OfficerUserId\" IS NOT NULL AND \"IsDeleted\" = false");
                entity.HasOne(c => c.OfficerUser)
                    .WithMany()
                    .HasForeignKey(c => c.OfficerUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<FellowshipAttendance>(entity =>
            {
                // Reports filter by centre and date range.
                entity.HasIndex(a => new { a.FellowshipCenterId, a.Date });
                entity.HasIndex(a => a.Date);
            });

            modelBuilder.Entity<Pastor>(entity =>
            {
                entity.Property(p => p.Name).HasMaxLength(150).IsRequired();
                entity.Property(p => p.NormalizedName).HasMaxLength(150).IsRequired();
                entity.Property(p => p.Email).HasMaxLength(254);
                entity.Property(p => p.PhoneNumber).HasMaxLength(40);
                entity.Property(p => p.Description).HasMaxLength(500);
                // Not unique: two different people can share a name. Duplicates are
                // caught by a warning the user must confirm.
                entity.HasIndex(p => p.NormalizedName);
            });

            modelBuilder.Entity<Service>(entity =>
            {
                entity.HasOne(s => s.Pastor)
                    .WithMany(p => p.Services)
                    .HasForeignKey(s => s.PastorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(s => s.PastorId);
            });

            var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var attendanceOfficerRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var fellowshipLeaderRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");
            var inventoryOfficerRoleId = Guid.Parse("44444444-4444-4444-4444-444444444444");
            var viewerRoleId = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var churchMemberRoleId = Guid.Parse("66666666-6666-6666-6666-666666666666");
            var accountsOfficerRoleId = Guid.Parse("77777777-7777-7777-7777-777777777777");
            var accountsAdminRoleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            var pastorRoleId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
            var fellowshipAdminRoleId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

            modelBuilder.Entity<Role>().HasData(
                new Role { Id = adminRoleId, Name = "Admin", Description = "Full access to church records, excluding Accounts Payable" },
                new Role { Id = attendanceOfficerRoleId, Name = "AttendanceOfficer", Description = "Manages Services and Attendance records" },
                // Was "FellowshipLeader"; same row, so people who had it keep it.
                new Role { Id = fellowshipLeaderRoleId, Name = "FellowshipOfficer", Description = "Records weekly attendance for the one House Fellowship centre assigned to them" },
                new Role { Id = fellowshipAdminRoleId, Name = "FellowshipAdmin", Description = "Oversees all House Fellowship centres: officer assignments, attendance and reports" },
                new Role { Id = inventoryOfficerRoleId, Name = "InventoryOfficer", Description = "Manages InventoryItem records" },
                new Role { Id = viewerRoleId, Name = "Viewer", Description = "Read-only access (retired)" },
                new Role { Id = churchMemberRoleId, Name = "ChurchMember", Description = "Submits and tracks personal reimbursement requests" },
                new Role { Id = accountsOfficerRoleId, Name = "AccountsOfficer", Description = "Reviews reimbursement requests and forwards them for final approval" },
                new Role { Id = accountsAdminRoleId, Name = "AccountsAdmin", Description = "Full access to all church records and Accounts Payable, including final approval and payment confirmation" },
                new Role { Id = pastorRoleId, Name = "Pastor", Description = "Retired. Pastors are now name records used on services, not a login role." }
            );

            var adminUserId = Guid.Parse("99999999-9999-9999-9999-999999999999");
            var adminUserRoleId = Guid.Parse("88888888-8888-8888-8888-888888888888");

            var adminPassword = BCrypt.Net.BCrypt.HashPassword("Admin@123");

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = adminUserId,
                    Email = "admin@churchportal.local",
                    Password = adminPassword
                }
            );

            modelBuilder.Entity<UserRole>().HasData(
                new UserRole
                {
                    Id = adminUserRoleId,
                    UserId = adminUserId,
                    RoleId = adminRoleId
                }
            );
        }
    }
}
