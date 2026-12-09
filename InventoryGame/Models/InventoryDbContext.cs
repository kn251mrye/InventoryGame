using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace InventoryGame.Models;

public partial class InventoryDbContext : DbContext
{
    public InventoryDbContext()
    {
    }

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Dungeon> Dungeons { get; set; }

    public virtual DbSet<DungeonRun> DungeonRuns { get; set; }

    public virtual DbSet<EquipSlot> EquipSlots { get; set; }

    public virtual DbSet<InventoryAudit> InventoryAudits { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<Player> Players { get; set; }

    public virtual DbSet<PlayerDungeon> PlayerDungeons { get; set; }

    public virtual DbSet<PlayerInventory> PlayerInventories { get; set; }

    public virtual DbSet<Rarity> Rarities { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Рядок підключення винесено в AppSettings, щоб не дублювати його в коді
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(InventoryGame.Services.AppSettings.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dungeon>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(400).HasDefaultValue("");
            entity.Property(e => e.DropChancePercent).HasDefaultValue(50);
            entity.Property(e => e.DurationSeconds).HasDefaultValue(12);
            entity.Property(e => e.IconPath).HasMaxLength(200);
            entity.Property(e => e.MaxDropRarityId).HasDefaultValue(2);
            entity.Property(e => e.MaxReward).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.MinDropRarityId).HasDefaultValue(1);
            entity.Property(e => e.MinReward).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.Name).HasMaxLength(100);

            entity.HasOne(d => d.MaxDropRarity).WithMany(p => p.DungeonMaxDropRarities)
                .HasForeignKey(d => d.MaxDropRarityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Dungeons_MaxDropRarity");

            entity.HasOne(d => d.MinDropRarity).WithMany(p => p.DungeonMinDropRarities)
                .HasForeignKey(d => d.MinDropRarityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Dungeons_MinDropRarity");
        });

        modelBuilder.Entity<DungeonRun>(entity =>
        {
            entity.HasKey(e => e.RunId);

            entity.HasIndex(e => new { e.PlayerId, e.CompletedAt }, "IX_DungeonRuns_Player_Date").IsDescending(false, true);

            entity.Property(e => e.CompletedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Reward).HasColumnType("decimal(38, 0)");

            entity.HasOne(d => d.DroppedItem).WithMany(p => p.DungeonRuns)
                .HasForeignKey(d => d.DroppedItemId)
                .HasConstraintName("FK_DungeonRuns_DroppedItem");

            entity.HasOne(d => d.DroppedRarity).WithMany(p => p.DungeonRuns)
                .HasForeignKey(d => d.DroppedRarityId)
                .HasConstraintName("FK_DungeonRuns_DroppedRarity");

            entity.HasOne(d => d.Dungeon).WithMany(p => p.DungeonRuns)
                .HasForeignKey(d => d.DungeonId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DungeonRuns_Dungeons");

            entity.HasOne(d => d.Player).WithMany(p => p.DungeonRuns)
                .HasForeignKey(d => d.PlayerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DungeonRuns_Players");
        });

        modelBuilder.Entity<EquipSlot>(entity =>
        {
            entity.HasKey(e => e.SlotId);

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<InventoryAudit>(entity =>
        {
            entity.HasKey(e => e.AuditId).HasName("PK__Inventor__A17F2398A688B9A6");

            entity.ToTable("Inventory_Audit");

            entity.Property(e => e.ActionDate).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.ActionType).HasMaxLength(50);
            entity.Property(e => e.Details).HasMaxLength(300);
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.Cost).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.IconPath).HasMaxLength(200);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.RarityId).HasDefaultValue(1);

            entity.HasOne(d => d.Rarity).WithMany(p => p.Items)
                .HasForeignKey(d => d.RarityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_Rarities");

            entity.HasOne(d => d.Slot).WithMany(p => p.Items)
                .HasForeignKey(d => d.SlotId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_EquipSlots");
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasIndex(e => e.LoginName, "UQ_Players_LoginName").IsUnique();

            entity.Property(e => e.LoginName).HasMaxLength(50);
            entity.Property(e => e.Nickname).HasMaxLength(50);
            entity.Property(e => e.PasswordHash).HasMaxLength(256);
            entity.Property(e => e.RoleName)
                .HasMaxLength(20)
                .HasDefaultValue("Player", "DF_Players_RoleName");
            entity.Property(e => e.Wealth).HasColumnType("decimal(38, 0)");
        });

        modelBuilder.Entity<PlayerDungeon>(entity =>
        {
            entity.HasKey(e => new { e.PlayerId, e.DungeonId });

            entity.Property(e => e.LastCompletedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Dungeon).WithMany(p => p.PlayerDungeons)
                .HasForeignKey(d => d.DungeonId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerDungeons_Dungeons");

            entity.HasOne(d => d.Player).WithMany(p => p.PlayerDungeons)
                .HasForeignKey(d => d.PlayerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerDungeons_Players");
        });

        modelBuilder.Entity<PlayerInventory>(entity =>
        {
            entity.HasKey(e => e.InventoryId);

            entity.ToTable("PlayerInventory", tb =>
                {
                    tb.HasTrigger("trg_AuditItemDeletion");
                    tb.HasTrigger("trg_CheckGridIndex");
                    tb.HasTrigger("trg_UpdateGearScore");
                });

            entity.HasIndex(e => e.PlayerId, "IX_PlayerInventory_PlayerId");

            entity.HasIndex(e => new { e.PlayerId, e.GridIndex }, "UQ_PlayerInventory_Player_GridIndex")
                .IsUnique()
                .HasFilter("([GridIndex] IS NOT NULL)");

            entity.HasOne(d => d.Item).WithMany(p => p.PlayerInventories)
                .HasForeignKey(d => d.ItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerInventory_Items");

            entity.HasOne(d => d.Player).WithMany(p => p.PlayerInventories)
                .HasForeignKey(d => d.PlayerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerInventory_Players");

            entity.HasOne(d => d.Rarity).WithMany(p => p.PlayerInventories)
                .HasForeignKey(d => d.RarityId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayerInventory_Rarities");
        });

        modelBuilder.Entity<Rarity>(entity =>
        {
            entity.Property(e => e.ColorHex).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(50);
            entity.Property(e => e.StatMultiplier).HasColumnType("decimal(4, 2)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
