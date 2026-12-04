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

    public virtual DbSet<EquipSlot> EquipSlots { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<Player> Players { get; set; }

    public virtual DbSet<PlayerDungeon> PlayerDungeons { get; set; }

    public virtual DbSet<PlayerInventory> PlayerInventories { get; set; }

    public virtual DbSet<Rarity> Rarities { get; set; }

    public virtual DbSet<VwDungeonPopularity> VwDungeonPopularities { get; set; }

    public virtual DbSet<VwPlayerItem> VwPlayerItems { get; set; }

    public virtual DbSet<VwRichPlayer> VwRichPlayers { get; set; }

    public virtual DbSet<VwSimplePlayer> VwSimplePlayers { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)

        => optionsBuilder.UseSqlServer("Server=localhost;Database=InventoryDB;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dungeon>(entity =>
        {
            entity.Property(e => e.MaxReward).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.MinReward).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<EquipSlot>(entity =>
        {
            entity.HasKey(e => e.SlotId);

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.Cost).HasColumnType("decimal(38, 0)");
            entity.Property(e => e.IconPath).HasMaxLength(200);
            entity.Property(e => e.Name).HasMaxLength(100);

            entity.HasOne(d => d.Slot).WithMany(p => p.Items)
                .HasForeignKey(d => d.SlotId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_EquipSlots");
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.Property(e => e.Nickname).HasMaxLength(50);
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

            entity.ToTable("PlayerInventory");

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

        modelBuilder.Entity<VwDungeonPopularity>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_DungeonPopularity");

            entity.Property(e => e.DungeonName).HasMaxLength(100);
        });

        modelBuilder.Entity<VwPlayerItem>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_PlayerItems");

            entity.Property(e => e.ItemName).HasMaxLength(100);
            entity.Property(e => e.Nickname).HasMaxLength(50);
        });

        modelBuilder.Entity<VwRichPlayer>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_RichPlayers");

            entity.Property(e => e.Nickname).HasMaxLength(50);
            entity.Property(e => e.PlayerId).ValueGeneratedOnAdd();
            entity.Property(e => e.Wealth).HasColumnType("decimal(38, 0)");
        });

        modelBuilder.Entity<VwSimplePlayer>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_SimplePlayers");

            entity.Property(e => e.Nickname).HasMaxLength(50);
            entity.Property(e => e.PlayerId).ValueGeneratedOnAdd();
            entity.Property(e => e.Wealth).HasColumnType("decimal(38, 0)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
