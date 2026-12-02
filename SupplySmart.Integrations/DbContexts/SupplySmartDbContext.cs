using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SupplySmart.Integrations.Models.Data;

namespace SupplySmart.Integrations.DbContexts
{
    public sealed class SupplySmartDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public DbSet<Organization> Organizations { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Container> Containers { get; set; }
        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }
        public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
        public DbSet<InventorySnapshot> InventorySnapshots { get; set; }

        public SupplySmartDbContext(
            DbContextOptions<SupplySmartDbContext> options
        ) : this(options, new HttpContextAccessor())
        {
        }

        public SupplySmartDbContext(
            DbContextOptions<SupplySmartDbContext> options,
            IHttpContextAccessor httpContextAccessor
        ) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
            SavingChanges += UpdateInventoryRevisions;
            ChangeTracker.StateChanged += UpdateTimestamps;
            ChangeTracker.Tracked += UpdateTimestamps;
        }

        private void UpdateInventoryRevisions(object? sender, SavingChangesEventArgs args)
        {
            foreach (var entry in ChangeTracker.Entries<InventoryItem>().Where(entry => entry.State == EntityState.Modified))
                entry.Property(item => item.Revision).CurrentValue = Guid.NewGuid();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Organization>(entity =>
            {
                entity.ToTable("Organizations");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(150);
                entity.Property(e => e.SecurityStamp).HasDefaultValueSql("NEWID()");

                entity.Property(e => e.Email)
                      .IsRequired()
                      .HasMaxLength(256);

                entity.HasIndex(e => e.Email)
                      .IsUnique();

                entity.Property(e => e.Role)
                      .HasConversion<string>()
                      .HasMaxLength(50)
                      .IsRequired();

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.Users)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Location>(entity =>
            {
                entity.ToTable("Locations");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.Locations)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Room>(entity =>
            {
                entity.ToTable("Rooms");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Kind).HasMaxLength(50);

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.Rooms)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Location)
                      .WithMany(l => l.Rooms)
                      .HasForeignKey(e => e.LocationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Container>(entity =>
            {
                entity.ToTable("Containers");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Kind).HasMaxLength(50);

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.Containers)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Room)
                      .WithMany(r => r.Containers)
                      .HasForeignKey(e => e.RoomId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Self-referencing relationship for infinite nesting
                // (Cabinet -> Shelf -> Bin)
                entity.HasOne(e => e.ParentContainer)
                      .WithMany(c => c.SubContainers)
                      .HasForeignKey(e => e.ParentContainerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.ToTable("InventoryItems");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(250);
                entity.Property(e => e.Sku).IsRequired().HasMaxLength(100);
                // Reject a stock write if another request changed the quantity we read.
                entity.Property(e => e.Quantity).IsConcurrencyToken();
                entity.Property(e => e.Revision).IsConcurrencyToken();
                entity.Property(e => e.UnitCost)
                      .HasColumnType("decimal(18,2)");

                entity.Property(e => e.Type)
                      .HasConversion<string>()
                      .HasMaxLength(50)
                      .IsRequired();

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.InventoryItems)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Container)
                      .WithMany(c => c.InventoryItems)
                      .HasForeignKey(e => e.ContainerId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("AuditLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Timestamp).HasConversion(
                    time => time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : time,
                    stored => DateTime.SpecifyKind(stored, DateTimeKind.Utc));
                entity.Property(e => e.UserEmail)
                      .IsRequired()
                      .HasMaxLength(256);

                entity.Property(e => e.ActionType)
                      .HasMaxLength(50);

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.AuditLogs)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<InventoryTransaction>(entity =>
            {
                entity.ToTable("InventoryTransactions");

                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();

                entity.Property(e => e.TransactionType)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.Property(e => e.UserEmail)
                      .IsRequired()
                      .HasMaxLength(256);

                entity.Property(e => e.ItemName)
                      .IsRequired()
                      .HasMaxLength(250);

                entity.Property(e => e.Sku)
                      .IsRequired()
                      .HasMaxLength(100);

                entity.Property(e => e.Notes)
                      .HasMaxLength(500);

                entity.HasOne(e => e.Organization)
                      .WithMany()
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.InventoryItem)
                      .WithMany()
                      .HasForeignKey(e => e.InventoryItemId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.OrganizationId);
                entity.HasIndex(e => e.InventoryItemId);
                entity.HasIndex(e => e.Timestamp);

                entity.HasIndex(e => new
                {
                    e.OrganizationId,
                    e.InventoryItemId,
                    e.Timestamp
                });
            });

            modelBuilder.Entity<NotificationTemplate>(entity =>
            {
                entity.ToTable("NotificationTemplates");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.TriggerType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.TemplateMarkdown).IsRequired();
                entity.Property(e => e.AdditionalRecipients).HasMaxLength(2000);

                entity.HasIndex(e => new { e.OrganizationId, e.TriggerType }).IsUnique();

                entity.HasOne(e => e.Organization)
                      .WithMany(o => o.NotificationTemplates)
                      .HasForeignKey(e => e.OrganizationId)
                      .OnDelete(DeleteBehavior.Cascade);
            });


            modelBuilder.Entity<InventorySnapshot>(entity =>
            {
                entity.ToTable("InventorySnapshots");

                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();

                entity.Property(e => e.SnapshotDateUtc)
                  .IsRequired();

                entity.Property(e => e.QuantityOnHand)
                  .IsRequired();

                entity.Property(e => e.MinimumThresholdAtSnapshot)
                  .IsRequired();

                entity.Property(e => e.UnitCostAtSnapshot)
                  .HasColumnType("decimal(18,2)")
                  .IsRequired();

                entity.Property(e => e.StatusAtSnapshot)
                  .IsRequired()
                  .HasMaxLength(50);

                entity.HasOne(e => e.Organization)
                  .WithMany()
                  .HasForeignKey(e => e.OrganizationId)
                  .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.InventoryItem)
                  .WithMany()
                  .HasForeignKey(e => new { e.OrganizationId, e.InventoryItemId })
                  .HasPrincipalKey(i => new { i.OrganizationId, i.Id })
                  .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ContainerAtSnapshot)
                  .WithMany()
                  .HasForeignKey(e => new { e.OrganizationId, e.ContainerIdAtSnapshot })
                  .HasPrincipalKey(c => new { c.OrganizationId, c.Id })
                  .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.OrganizationId);
                entity.HasIndex(e => e.InventoryItemId);
                entity.HasIndex(e => e.ContainerIdAtSnapshot);
                entity.HasIndex(e => e.SnapshotDateUtc);

                entity.HasIndex(e => new
                {
                    e.OrganizationId,
                    e.InventoryItemId,
                    e.SnapshotDateUtc
                });
            });
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            RotateChangedUserSecurityStamps();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            RotateChangedUserSecurityStamps();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void RotateChangedUserSecurityStamps()
        {
            ChangeTracker.DetectChanges();
            foreach (var entry in ChangeTracker.Entries<User>().Where(e => e.State == EntityState.Modified))
            {
                if (entry.Property(u => u.PasswordHash).IsModified || entry.Property(u => u.Role).IsModified ||
                    entry.Property(u => u.OrganizationId).IsModified || entry.Property(u => u.Email).IsModified)
                {
                    entry.Property(u => u.SecurityStamp).CurrentValue = Guid.NewGuid();
                }
            }
        }

        private void UpdateTimestamps(
            object? sender,
            EntityEntryEventArgs e
        )
        {
            if (e.Entry.Entity is not IEntityBase entityWithTimeStamps)
            {
                return;
            }

            var now = DateTime.UtcNow;

            var userName = GetFormattedUserName(
                _httpContextAccessor.HttpContext?.User?.Claims
            );

            switch (e.Entry.State)
            {
                case EntityState.Modified:
                    entityWithTimeStamps.LastUpdatedDateUtc = now;
                    entityWithTimeStamps.LastUpdatedBy = userName;
                    break;

                case EntityState.Added:
                    entityWithTimeStamps.CreatedDateUtc = now;
                    entityWithTimeStamps.LastUpdatedDateUtc = now;

                    if (string.IsNullOrWhiteSpace(
                        entityWithTimeStamps.CreatedBy
                    ))
                    {
                        entityWithTimeStamps.CreatedBy = userName;
                    }

                    if (string.IsNullOrWhiteSpace(
                        entityWithTimeStamps.LastUpdatedBy
                    ))
                    {
                        entityWithTimeStamps.LastUpdatedBy = userName;
                    }

                    break;
            }
        }

        private static string GetFormattedUserName(
            IEnumerable<Claim>? claims
        )
        {
            if (claims == null)
            {
                return "System/Unauthenticated";
            }

            var claimsList = claims.ToList();

            var email = claimsList
                .FirstOrDefault(x => x.Type == ClaimTypes.Email)
                ?.Value ?? "n/a";

            return $"User ({email})";
        }
    }
}
