using CarbonKickers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonKickers.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<TripLog> TripLogs => Set<TripLog>();
    public DbSet<TransportMode> TransportModes => Set<TransportMode>();
    public DbSet<Challenge> Challenges => Set<Challenge>();
    public DbSet<League> Leagues => Set<League>();
    public DbSet<LeagueParticipant> LeagueParticipants => Set<LeagueParticipant>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<LeagueTierRule> LeagueTierRules => Set<LeagueTierRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.Role).HasConversion<string>();

            entity
                .HasOne(u => u.DefaultBaselineTransportMode)
                .WithMany()
                .HasForeignKey(u => u.DefaultBaselineTransportModeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Transport-mode
        modelBuilder.Entity<TransportMode>(entity =>
        {
            entity.HasKey(mode => mode.Id);

            entity.Property(mode => mode.ModeName).HasMaxLength(50).IsRequired();
            entity.Property(mode => mode.IsActive).HasDefaultValue(true).IsRequired();

            entity.HasIndex(mode => mode.ModeName).IsUnique();
        });

        // Configure TripLog (Relationships with Mode and BaselineMode)
        modelBuilder.Entity<TripLog>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity
                .HasOne<User>()
                .WithMany(u => u.TripLogs)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(t => t.TransportMode)
                .WithMany()
                .HasForeignKey(t => t.TransportModeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.BaselineTransportMode)
                .WithMany()
                .HasForeignKey(t => t.BaselineTransportModeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(t => t.OriginPlaceId).HasMaxLength(255);

            entity.Property(t => t.DestinationPlaceId).HasMaxLength(255);

            entity.Property(t => t.ActualRouteMode).HasMaxLength(30).IsRequired();

            entity.Property(t => t.BaselineRouteMode).HasMaxLength(30).IsRequired();
        });

        // Configure Challenge (Challenger and Opponent relations)
        modelBuilder.Entity<Challenge>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Status).HasConversion<string>();

            entity
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.ChallengerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.OpponentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure UserBadge (Unique user per badge)
        modelBuilder.Entity<UserBadge>(entity =>
        {
            entity.HasKey(ub => ub.Id);
            entity.HasIndex(ub => new { ub.UserId, ub.BadgeId }).IsUnique();

            entity
                .HasOne<User>()
                .WithMany(u => u.UserBadges)
                .HasForeignKey(ub => ub.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne<Badge>()
                .WithMany(b => b.UserBadges)
                .HasForeignKey(ub => ub.BadgeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure League
        modelBuilder.Entity<League>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.HasIndex(l => new { l.TierName, l.StartDate, l.EndDate }).IsUnique();
        });

        // Configure LeagueParticipant
        modelBuilder.Entity<LeagueParticipant>(entity =>
        {
            entity.HasKey(lp => lp.Id);
            entity.HasIndex(lp => new { lp.UserId, lp.LeagueId }).IsUnique();

            entity
                .HasOne<League>()
                .WithMany(l => l.Participants)
                .HasForeignKey(lp => lp.LeagueId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne<User>()
                .WithMany(u => u.LeagueParticipants)
                .HasForeignKey(lp => lp.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LeagueTierRule>(entity =>
        {
            entity.HasKey(rule => rule.Id);

            entity.Property(rule => rule.TierName).HasMaxLength(50).IsRequired();

            entity.HasIndex(rule => rule.TierName).IsUnique();

            entity.Property(rule => rule.IsActive).HasDefaultValue(true).IsRequired();

            entity.HasData(
                new LeagueTierRule
                {
                    Id = 1,
                    TierName = "Bronze",
                    MinXp = 0,
                    MaxXp = 99,
                    IsActive = true,
                },
                new LeagueTierRule
                {
                    Id = 2,
                    TierName = "Silver",
                    MinXp = 100,
                    MaxXp = 299,
                    IsActive = true,
                },
                new LeagueTierRule
                {
                    Id = 3,
                    TierName = "Gold",
                    MinXp = 300,
                    MaxXp = 699,
                    IsActive = true,
                },
                new LeagueTierRule
                {
                    Id = 4,
                    TierName = "Diamond",
                    MinXp = 700,
                    MaxXp = null,
                    IsActive = true,
                }
            );
        });
    }
}
