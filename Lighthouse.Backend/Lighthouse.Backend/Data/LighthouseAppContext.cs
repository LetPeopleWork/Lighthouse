using Lighthouse.Backend.Modules.Forecasting.Domain;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using UnitTypeLossNotice = Lighthouse.Backend.Modules.OrganisationSetup.Domain.UnitTypeLossNotice;
using MappingOrigin = Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping.MappingOrigin;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lighthouse.Backend.Data
{
    public partial class LighthouseAppContext(
        DbContextOptions<LighthouseAppContext> options,
        ICryptoService cryptoService,
        ILogger<LighthouseAppContext> logger)
        : DbContext(options)
    {
        private static readonly JsonSerializerOptions RefinementSettingsJson = new(JsonSerializerDefaults.General);

        private static readonly JsonSerializerOptions RefreshFindingsJson = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

        public DbSet<Team> Teams { get; set; } = null!;

        public DbSet<LeafCapacity> LeafCapacities { get; set; } = null!;

        public DbSet<ForecastFingerprint> ForecastFingerprints { get; set; } = null!;

        public DbSet<Feature> Features { get; set; } = null!;

        public DbSet<Portfolio> Portfolios { get; set; } = null!;

        /// <summary>The level of the upper unit a Delivery belongs to, kept under the column name it had when only one level held Deliveries.</summary>
        public const string DeliveryUpperUnitLevelColumn = "PortfolioLevelId";

        public DbSet<WorkTrackingSystemConnection> WorkTrackingSystemConnections { get; set; } = null!;

        public DbSet<AppSetting> AppSettings { get; set; } = null!;

        public DbSet<OptionalFeature> OptionalFeatures { get; set; } = null!;

        public DbSet<WorkItem> WorkItems { get; set; } = null!;

        public DbSet<WorkItemStateTransition> WorkItemStateTransitions { get; set; } = null!;

        public DbSet<FeatureStateTransition> FeatureStateTransitions { get; set; } = null!;

        public DbSet<TerminologyEntry> TerminologyEntries { get; set; } = null!;

        public DbSet<LicenseInformation> LicenseInformation { get; set; } = null!;

        public DbSet<Delivery> Deliveries { get; set; } = null!;

        public DbSet<DeliveryMetricSnapshot> DeliveryMetricSnapshots { get; set; } = null!;

        public DbSet<DeliveryClosureRecord> DeliveryClosureRecords { get; set; } = null!;

        public DbSet<DeliveryNote> DeliveryNotes { get; set; } = null!;

        public DbSet<BlackoutPeriod> BlackoutPeriods { get; set; } = null!;

        public DbSet<RecurringBlackoutRule> RecurringBlackoutRules { get; set; } = null!;

        public DbSet<RefreshLog> RefreshLogs { get; set; } = null!;

        public DbSet<ApiKey> ApiKeys { get; set; } = null!;

        public DbSet<UserProfile> UserProfiles { get; set; } = null!;

        public DbSet<UserPermission> UserPermissions { get; set; } = null!;

        public DbSet<RbacGroupMapping> RbacGroupMappings { get; set; } = null!;

        public DbSet<EveryoneSignedInSetting> EveryoneSignedInSettings { get; set; } = null!;

        public DbSet<ApiKeyPermission> ApiKeyPermissions { get; set; } = null!;

        public DbSet<EmbedSessionToken> EmbedSessionTokens { get; set; } = null!;

        public DbSet<OAuthCredential> OAuthCredentials { get; set; } = null!;

        public DbSet<WorkItemBlockedTransition> WorkItemBlockedTransitions { get; set; } = null!;

        public DbSet<FeatureBlockedTransition> FeatureBlockedTransitions { get; set; } = null!;

        public DbSet<BlockedCountSnapshot> BlockedCountSnapshots { get; set; } = null!;

        public DbSet<PercentilesOverTimeSnapshot> PercentilesOverTimeSnapshots { get; set; } = null!;

        public DbSet<ProcessBehaviorSnapshot> ProcessBehaviorSnapshots { get; set; } = null!;

        public DbSet<WithinSleSnapshot> WithinSleSnapshots { get; set; } = null!;

        public DbSet<UsageDataConsent> UsageDataConsents { get; set; } = null!;

        public DbSet<ConnectionHealthVerdict> ConnectionHealthVerdicts { get; set; } = null!;

        public DbSet<SizingLogEntry> SizingLogEntries { get; set; } = null!;

        public DbSet<Report> Reports { get; set; } = null!;

        public DbSet<ReportNote> ReportNotes { get; set; } = null!;

        public DbSet<OrganisationStructureRecord> OrganisationStructures { get; set; } = null!;

        public DbSet<LevelRecord> Levels { get; set; } = null!;

        public DbSet<ConnectionMappingRecord> ConnectionMappings { get; set; } = null!;

        public DbSet<ConnectionLevelMappingRecord> ConnectionLevelMappings { get; set; } = null!;

        public DbSet<UnitTypeLossNotice> UnitTypeLossNotices { get; set; } = null!;

        public DbSet<UpgradeNoteDismissalRecord> UpgradeNoteDismissals { get; set; } = null!;

        public DbSet<ItemMovedAtUpgradeRecord> ItemsMovedAtUpgrade { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Restore SQLite's legacy double-quoted-string tolerance on every EF-opened connection.
            // No-op for non-SQLite providers. See SqliteLegacyDoubleQuotedStringInterceptor for rationale
            // (the SQLite engine fixed for CVE-2025-6965 exposed a latent migration-SQL reliance).
            optionsBuilder.AddInterceptors(SqliteLegacyDoubleQuotedStringInterceptor.Instance);
            base.OnConfiguring(optionsBuilder);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // Apply UTC converter to ALL DateTime properties in the database
            configurationBuilder.Properties<DateTime>()
                .HaveConversion<Converters.UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AppSetting>().HasKey(a => a.Key);
            modelBuilder.Entity<OptionalFeature>().HasKey(a => a.Key);
            modelBuilder.Entity<LicenseInformation>().HasKey(li => li.Id);

            modelBuilder.Entity<UserProfile>()
                .HasIndex(up => up.Subject)
                .IsUnique();

            modelBuilder.Entity<UserProfile>()
                .Property(up => up.Subject)
                .IsRequired();

            modelBuilder.Entity<UserProfile>()
                .Property(up => up.SubjectClaimType)
                .IsRequired();

            modelBuilder.Entity<ApiKey>()
                .HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(key => key.OwnerUserProfileId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ApiKey>()
                .HasIndex(key => key.OwnerSubject);

            modelBuilder.Entity<ApiKey>()
                .HasIndex(key => key.PublicId)
                .IsUnique();

            modelBuilder.Entity<ApiKey>()
                .HasIndex(key => key.KeyDigest)
                .IsUnique();

            modelBuilder.Entity<UserPermission>()
                .HasIndex(p => new { p.UserProfileId, p.Role, p.ScopeType, p.ScopeId })
                .IsUnique();

            modelBuilder.Entity<UserPermission>()
                .HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(p => p.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RbacGroupMapping>()
                .HasIndex(m => new { m.GroupValue, m.Role, m.ScopeType, m.ScopeId })
                .IsUnique();

            modelBuilder.Entity<RbacGroupMapping>()
                .Property(m => m.GroupValue)
                .IsRequired();

            modelBuilder.Entity<ApiKeyPermission>()
                .HasOne<ApiKey>()
                .WithMany()
                .HasForeignKey(p => p.ApiKeyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ApiKeyPermission>()
                .HasIndex(p => p.ApiKeyId);

            modelBuilder.Entity<ApiKeyPermission>()
                .HasIndex(p => new { p.ScopeType, p.ScopeId });

            modelBuilder.Entity<EmbedSessionToken>()
                .HasIndex(t => t.TokenId)
                .IsUnique();

            modelBuilder.Entity<EmbedSessionToken>()
                .HasIndex(t => t.HandshakeNonceHash);

            modelBuilder.Entity<UsageDataConsent>()
                .HasIndex(c => c.TokenHash)
                .IsUnique();

            // "Is anyone still consenting" is asked on a schedule for as long as the feature is on,
            // and it filters on exactly these two columns. Without this it is a table scan over every
            // browser that ever answered.
            modelBuilder.Entity<UsageDataConsent>()
                .HasIndex(c => new { c.Decision, c.LastSeenAt });

            // Subject is deliberately not a foreign key: a session token can name someone who has no profile
            // row yet, because profiles are only created the first time that person actually arrives.
            modelBuilder.Entity<EmbedSessionToken>()
                .HasIndex(t => t.Subject);

            modelBuilder.Entity<EmbedSessionToken>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_EmbedSessionTokens_GrantOrRefusal",
                    """("TokenId" IS NOT NULL AND "SecretHash" IS NOT NULL AND "RefusalCode" IS NULL) OR ("TokenId" IS NULL AND "SecretHash" IS NULL AND "RefusalCode" IS NOT NULL)"""));

            // Explicit: ApiKeyId is optional now, and EF's default for an optional relationship is
            // ClientSetNull, which would null the link instead of removing the sessions. Deleting an API key
            // has to cut off the embed sessions it opened, or revoking a key stops meaning anything.
            modelBuilder.Entity<EmbedSessionToken>()
                .HasOne<ApiKey>()
                .WithMany()
                .HasForeignKey(t => t.ApiKeyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TerminologyEntry>().HasKey(t => t.Id);
            modelBuilder.Entity<TerminologyEntry>()
                .Property(t => t.Id)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<TerminologyEntry>()
                .Property(t => t.Key)
                .IsRequired();
            modelBuilder.Entity<TerminologyEntry>()
                .HasIndex(t => t.Key)
                .IsUnique();
            modelBuilder.Entity<TerminologyEntry>()
                .Property(t => t.Description)
                .IsRequired();
            modelBuilder.Entity<TerminologyEntry>()
                .Property(t => t.DefaultValue)
                .IsRequired();

            ConfigureUnits(modelBuilder);

            modelBuilder.Entity<FeatureWork>(work => work
                .HasOne<Team>()
                .WithMany()
                .HasForeignKey(UnitLevelColumn.For(work, nameof(FeatureWork.TeamId), LevelId.Team))
                .OnDelete(DeleteBehavior.Cascade));

            modelBuilder.Entity<FeatureWork>()
                .HasOne(fw => fw.Feature)
                .WithMany(f => f.FeatureWork)
                .HasForeignKey(fw => fw.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FeatureWork>()
                .HasIndex(fw => new { fw.FeatureId, fw.TeamId })
                .IsUnique();

            modelBuilder.Entity<WhenForecast>()
                .HasOne<Feature>()
                .WithMany()
                .HasForeignKey(wf => wf.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            // Start rows are a type of their own so the completion rows never fold a start day in. Both live
            // in the ForecastBase table, so the two foreign keys need columns of their own - left to
            // convention EF would invent FeatureId1 and TeamId1.
            modelBuilder.Entity<StartForecast>()
                .HasOne<Feature>()
                .WithMany()
                .HasForeignKey(sf => sf.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StartForecast>()
                .Property(sf => sf.FeatureId)
                .HasColumnName("StartFeatureId");

            modelBuilder.Entity<StartForecast>()
                .Property(sf => sf.TeamId)
                .HasColumnName("StartTeamId");

            // Deleted with the team rather than orphaned, which is the opposite of what the completion
            // rows beside them do. A start row means "this is when that team gets to it", so once the
            // team is gone the row says nothing - and worse, nulling its team would leave it
            // indistinguishable from the Feature's own row, which is the one whose team is null by
            // design. A Feature would then report one team's start as its own until the next forecast
            // happened to rewrite it, silently and with no way for a reader to tell.
            modelBuilder.Entity<StartForecast>(start => start
                .HasOne<Team>()
                .WithMany()
                .HasForeignKey(UnitLevelColumn.For(start, nameof(StartForecast.TeamId), LevelId.Team, "StartTeamLevelId", nullable: true))
                .OnDelete(DeleteBehavior.Cascade));

            modelBuilder.Entity<IndividualSimulationResult>()
                .HasOne(isr => isr.Forecast)
                .WithMany(f => f.SimulationResults)
                .HasForeignKey(isr => isr.ForecastId)
                .OnDelete(DeleteBehavior.Cascade);

            // EF names the columns of a many-to-many table after the navigations on either side, so dropping one of
            // them would rename a column. Stating the table here keeps today's schema whichever navigations remain.
            modelBuilder.Entity<Feature>()
                .HasMany(f => f.UpperUnits)
                .WithMany()
                .UsingEntity(
                    "FeaturePortfolio",
                    toPortfolio => toPortfolio.HasOne(typeof(Portfolio)).WithMany().HasForeignKey("PortfoliosLevelId", "PortfoliosId").OnDelete(DeleteBehavior.Cascade),
                    toFeature => toFeature.HasOne(typeof(Feature)).WithMany().HasForeignKey("FeaturesId").OnDelete(DeleteBehavior.Cascade),
                    join =>
                    {
                        join.ToTable("FeaturePortfolio");
                        UnitLevelColumn.ForUpperUnit(join, "PortfoliosId");
                        join.HasKey("FeaturesId", "PortfoliosLevelId", "PortfoliosId");
                        join.HasIndex("PortfoliosLevelId", "PortfoliosId");
                    });

            // A deleted upper unit holds nothing, so the item waits, unheld, for the next upper unit whose query returns it.
            modelBuilder.Entity<Feature>(feature =>
            {
                feature.Property(item => item.HolderUnitId);
                feature.HasOne<Portfolio>()
                    .WithMany()
                    .HasForeignKey(UnitLevelColumn.ForUpperUnit(feature, nameof(Feature.HolderUnitId), "HolderLevelId", nullable: true))
                    .OnDelete(DeleteBehavior.SetNull);
                feature.HasIndex("HolderLevelId", nameof(Feature.HolderUnitId));
            });

            modelBuilder.Entity<Feature>()
                .HasMany(f => f.DependsOnReferences)
                .WithOne()
                .HasForeignKey(r => r.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            // The navigation hands out a read-only view, so EF has to reach the list behind it to fill it.
            modelBuilder.Entity<Feature>()
                .Navigation(f => f.DependsOnReferences)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            // Every member is read-only, which convention does not pick up, so each one is named here.
            modelBuilder.Entity<FeatureDependencyReference>(entity =>
            {
                entity.HasKey(r => r.Id);

                entity.Property(r => r.ReferenceId).IsRequired();

                entity.Property(r => r.Source);

                entity.HasIndex(r => new { r.FeatureId, r.ReferenceId }).IsUnique();
            });

            modelBuilder.Entity<LeafCapacity>(capacity =>
            {
                capacity.HasKey(c => c.TeamId);
                capacity.Property(c => c.TeamId).ValueGeneratedNever();
                capacity.HasOne(c => c.Team).WithOne().HasForeignKey<LeafCapacity>(UnitLevelColumn.For(capacity, nameof(LeafCapacity.TeamId), LevelId.Team)).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(LighthouseAppContext).Assembly);

            modelBuilder.Entity<ForecastFingerprint>(fingerprint =>
            {
                fingerprint.HasKey(f => f.PortfolioId);
                fingerprint.Property(f => f.PortfolioId).ValueGeneratedNever();
                fingerprint.HasOne<Portfolio>().WithOne().HasForeignKey<ForecastFingerprint>(UnitLevelColumn.ForUpperUnit(fingerprint, nameof(ForecastFingerprint.PortfolioId))).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Unit>()
                .Property(unit => unit.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<WorkTrackingSystemConnection>()
                .Property(c => c.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<Delivery>()
                .Property(d => d.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<UserProfile>()
                .Property(up => up.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<RbacGroupMapping>()
                .Property(m => m.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<EveryoneSignedInSetting>()
                .Property(setting => setting.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<ApiKey>()
                .Property(k => k.ConcurrencyToken)
                .IsConcurrencyToken();

            modelBuilder.Entity<Portfolio>()
                .Property(p => p.InfersDefaultFeatureSize)
                .HasDefaultValue(true)
                .HasSentinel(true);

            // Only the forecast run writes this, with a targeted update. A Portfolio loaded before that run
            // and saved after it would otherwise write back the value it was loaded with.
            modelBuilder.Entity<Portfolio>()
                .Property(p => p.ForecastInputFingerprint)
                .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

            modelBuilder.Entity<Unit>()
                .Property<SettingSource>("storedParentOverrideSource")
                .HasColumnName(nameof(Unit.ParentOverrideSource));

            modelBuilder.Entity<Portfolio>()
                .Property<SettingSource>("storedDependencyFieldSource")
                .HasColumnName(nameof(Portfolio.DependencyFieldSource));

            modelBuilder.Entity<Portfolio>()
                .Property<SettingSource>("storedSizeEstimateFieldSource")
                .HasColumnName(nameof(Portfolio.SizeEstimateFieldSource));

            modelBuilder.Entity<Portfolio>()
                .Property<SettingSource>("storedFeatureOwnerFieldSource")
                .HasColumnName(nameof(Portfolio.FeatureOwnerFieldSource));

            modelBuilder.Entity<Unit>()
                .Property<SettingSource>("storedEstimationSource")
                .HasColumnName(nameof(Unit.EstimationSource));

            modelBuilder.Entity<WorkItem>(item => item
                .HasOne(wi => wi.Team)
                .WithMany()
                .HasForeignKey(UnitLevelColumn.For(item, nameof(WorkItem.TeamId), LevelId.Team)));

            modelBuilder.Entity<WorkItemStateTransition>()
                .HasOne<WorkItem>()
                .WithMany()
                .HasForeignKey(t => t.WorkItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<WorkItemStateTransition>()
                .HasIndex(t => new { t.WorkItemId, t.TransitionedAt });

            modelBuilder.Entity<WorkItemBlockedTransition>()
                .HasOne<WorkItem>()
                .WithMany()
                .HasForeignKey(t => t.WorkItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<WorkItemBlockedTransition>()
                .HasIndex(t => new { t.WorkItemId, t.EnteredAt });

            modelBuilder.Entity<BlockedCountSnapshot>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => new { s.OwnerId, s.OwnerType, s.LevelId, s.RecordedAt })
                      .IsUnique();
            });

            modelBuilder.Entity<PercentilesOverTimeSnapshot>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => new { s.OwnerId, s.OwnerType, s.LevelId, s.MetricType, s.Horizon, s.RecordedAt })
                      .IsUnique();
            });

            modelBuilder.Entity<ProcessBehaviorSnapshot>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => new { s.OwnerId, s.OwnerType, s.LevelId, s.MetricType, s.RecordedAt })
                      .IsUnique();
            });

            modelBuilder.Entity<WithinSleSnapshot>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => new { s.OwnerId, s.OwnerType, s.LevelId, s.Horizon, s.RecordedAt })
                      .IsUnique();
            });

            modelBuilder.Entity<FeatureStateTransition>()
                .HasOne<Feature>()
                .WithMany()
                .HasForeignKey(t => t.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FeatureStateTransition>()
                .HasIndex(t => new { t.FeatureId, t.TransitionedAt });

            modelBuilder.Entity<FeatureBlockedTransition>()
                .HasOne<Feature>()
                .WithMany()
                .HasForeignKey(t => t.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FeatureBlockedTransition>(transition => transition
                .HasOne<Portfolio>()
                .WithMany()
                .HasForeignKey(UnitLevelColumn.ForUpperUnit(transition, nameof(FeatureBlockedTransition.PortfolioId)))
                .OnDelete(DeleteBehavior.Cascade));

            modelBuilder.Entity<FeatureBlockedTransition>()
                .HasIndex(t => new { t.PortfolioId, t.EnteredAt });

            modelBuilder.Entity<FeatureBlockedTransition>()
                .HasIndex(t => new { t.FeatureId, t.PortfolioId });

            modelBuilder.Entity<Portfolio>(portfolio => portfolio
                .HasOne(p => p.OwningTeam)
                .WithMany()
                .HasForeignKey(UnitLevelColumn.For(portfolio, nameof(Portfolio.OwningTeamId), LevelId.Team, nullable: true))
                .OnDelete(DeleteBehavior.SetNull));

            modelBuilder.Entity<WhenForecast>(when => when
                .HasOne<Team>()
                .WithMany()
                .HasForeignKey(UnitLevelColumn.For(when, nameof(WhenForecast.TeamId), LevelId.Team, nullable: true))
                .OnDelete(DeleteBehavior.SetNull));

            // A unit keeps the id of its connection alone, so the key and its cascade are stated here: no navigation says them.
            modelBuilder.Entity<Unit>()
                .HasOne<WorkTrackingSystemConnection>()
                .WithMany()
                .HasForeignKey(unit => unit.WorkTrackingSystemConnectionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<WorkTrackingSystemConnection>(entity =>
            {
                entity.HasMany(e => e.Options)
                      .WithOne(option => option.WorkTrackingSystemConnection)
                      .HasForeignKey(option => option.WorkTrackingSystemConnectionId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.AdditionalFieldDefinitions)
                      .WithOne(afd => afd.WorkTrackingSystemConnection)
                      .HasForeignKey(afd => afd.WorkTrackingSystemConnectionId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.WriteBackMappingDefinitions)
                      .WithOne(wbm => wbm.WorkTrackingSystemConnection)
                      .HasForeignKey(wbm => wbm.WorkTrackingSystemConnectionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<OAuthCredential>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.HasOne<WorkTrackingSystemConnection>()
                      .WithMany()
                      .HasForeignKey(c => c.WorkTrackingSystemConnectionId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(c => c.WorkTrackingSystemConnectionId)
                      .IsUnique();
            });

            modelBuilder.Entity<ConnectionHealthVerdict>(entity =>
            {
                entity.HasKey(v => v.Id);
                entity.HasOne<WorkTrackingSystemConnection>()
                      .WithMany()
                      .HasForeignKey(v => v.WorkTrackingSystemConnectionId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(v => v.WorkTrackingSystemConnectionId)
                      .IsUnique();
            });

            modelBuilder.Entity<WriteBackMappingDefinition>(entity =>
            {
                entity.HasOne(wbm => wbm.AdditionalFieldDefinition)
                      .WithMany()
                      .HasForeignKey(wbm => wbm.AdditionalFieldDefinitionId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            var dictionaryConverter = new ValueConverter<Dictionary<int, string?>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new Dictionary<int, string?>()
                    : JsonSerializer.Deserialize<Dictionary<int, string?>>(v, (JsonSerializerOptions?)null)
                      ?? new Dictionary<int, string?>()
            );

            var dictionaryComparer = new ValueComparer<Dictionary<int, string?>>(
                (c1, c2) => c1!.SequenceEqual(c2!),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => c.ToDictionary(k => k.Key, v => v.Value)
            );

            modelBuilder.Entity<WorkItem>()
                .Property(wi => wi.AdditionalFieldValues)
                .HasConversion(dictionaryConverter)
                .Metadata.SetValueComparer(dictionaryComparer);

            modelBuilder.Entity<Feature>()
                .Property(f => f.AdditionalFieldValues)
                .HasConversion(dictionaryConverter)
                .Metadata.SetValueComparer(dictionaryComparer);

            modelBuilder.Entity<Delivery>(delivery =>
            {
                delivery.Property(d => d.UpperUnitId).HasColumnName("PortfolioId");
                // Resolved before HasOne: otherwise EF first gives the relationship shadow keys named after
                // Portfolio, and the stored PortfolioId column would be claimed twice.
                var upperUnit = UnitLevelColumn.ForUpperUnit(delivery, nameof(Delivery.UpperUnitId), DeliveryUpperUnitLevelColumn);
                delivery.HasOne<Portfolio>()
                    .WithMany()
                    .HasForeignKey(upperUnit)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Delivery>().Ignore(d => d.FeatureIds);

            modelBuilder.Entity<Delivery>()
                .HasMany<DeliveryFeature>(Delivery.FeatureLinks)
                .WithOne()
                .HasForeignKey(link => link.DeliveryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DeliveryFeature>(link =>
            {
                link.ToTable("DeliveryFeature");
                link.HasKey(l => new { l.DeliveryId, l.FeatureId });
                link.Property(l => l.FeatureId).HasColumnName("FeaturesId");
                link.HasIndex(l => l.FeatureId);

                link.HasOne<Feature>()
                    .WithMany()
                    .HasForeignKey(l => l.FeatureId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<DeliveryMetricSnapshot>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasOne<Delivery>()
                      .WithMany()
                      .HasForeignKey(s => s.DeliveryId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Legacy instant key, dropped in the contract release that drops RecordedAt.
                entity.HasIndex(s => new { s.DeliveryId, s.RecordedAt })
                      .IsUnique();

                entity.HasIndex(s => new { s.DeliveryId, s.RecordedDay })
                      .IsUnique();
            });

            modelBuilder.Entity<DeliveryClosureRecord>(entity =>
            {
                // The Delivery's own id is the key, so a second closure for the same Delivery cannot
                // be written at all rather than being rejected by a check somebody has to remember.
                entity.HasKey(r => r.DeliveryId);

                entity.HasOne<Delivery>()
                      .WithOne()
                      .HasForeignKey<DeliveryClosureRecord>(r => r.DeliveryId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<DeliveryNote>(entity =>
            {
                entity.HasKey(n => n.Id);

                entity.HasOne<Delivery>()
                      .WithMany()
                      .HasForeignKey(n => n.DeliveryId)
                      .OnDelete(DeleteBehavior.Cascade);

                // The author reference is cleared rather than cascading: removing somebody must not
                // remove what they wrote. The captured display name is what keeps the note readable.
                entity.HasOne<UserProfile>()
                      .WithMany()
                      .HasForeignKey(n => n.AuthorUserProfileId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(n => n.DeliveryId);
            });

            modelBuilder.Entity<BlackoutPeriod>().HasKey(bp => bp.Id);
            modelBuilder.Entity<BlackoutPeriod>()
                .Property(bp => bp.Id)
                .ValueGeneratedOnAdd();

            modelBuilder.Entity<RecurringBlackoutRule>().HasKey(r => r.Id);
            modelBuilder.Entity<RecurringBlackoutRule>()
                .Property(r => r.Id)
                .ValueGeneratedOnAdd();

            var weekdaysConverter = new ValueConverter<IReadOnlyList<DayOfWeek>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<DayOfWeek>()
                    : JsonSerializer.Deserialize<List<DayOfWeek>>(v, (JsonSerializerOptions?)null)
                      ?? new List<DayOfWeek>()
            );

            var weekdaysComparer = new ValueComparer<IReadOnlyList<DayOfWeek>>(
                (c1, c2) => c1!.SequenceEqual(c2!),
                c => c.Aggregate(0, (hash, value) => HashCode.Combine(hash, value.GetHashCode())),
                c => c.ToList()
            );

            modelBuilder.Entity<RecurringBlackoutRule>()
                .Property(r => r.Weekdays)
                .HasConversion(weekdaysConverter)
                .Metadata.SetValueComparer(weekdaysComparer);

            var stateMappingsConverter = new ValueConverter<List<StateMapping>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<StateMapping>()
                    : JsonSerializer.Deserialize<List<StateMapping>>(v, (JsonSerializerOptions?)null)
                      ?? new List<StateMapping>()
            );

            var stateMappingsComparer = new ValueComparer<List<StateMapping>>(
                (c1, c2) => JsonSerializer.Serialize(c1, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(c2, (JsonSerializerOptions?)null),
                c => JsonSerializer.Serialize(c, (JsonSerializerOptions?)null).GetHashCode(),
                c => JsonSerializer.Deserialize<List<StateMapping>>(JsonSerializer.Serialize(c, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null)!
            );

            modelBuilder.Entity<Unit>()
                .Property(unit => unit.StateMappings)
                .HasConversion(stateMappingsConverter)
                .Metadata.SetValueComparer(stateMappingsComparer);

            var cycleTimeDefinitionsConverter = new ValueConverter<List<CycleTimeDefinition>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<CycleTimeDefinition>()
                    : JsonSerializer.Deserialize<List<CycleTimeDefinition>>(v, (JsonSerializerOptions?)null)
                      ?? new List<CycleTimeDefinition>()
            );

            var cycleTimeDefinitionsComparer = new ValueComparer<List<CycleTimeDefinition>>(
                (c1, c2) => JsonSerializer.Serialize(c1, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(c2, (JsonSerializerOptions?)null),
                c => JsonSerializer.Serialize(c, (JsonSerializerOptions?)null).GetHashCode(),
                c => JsonSerializer.Deserialize<List<CycleTimeDefinition>>(JsonSerializer.Serialize(c, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null)!
            );

            modelBuilder.Entity<Unit>()
                .Property(unit => unit.CycleTimeDefinitions)
                .HasConversion(cycleTimeDefinitionsConverter)
                .Metadata.SetValueComparer(cycleTimeDefinitionsComparer);

            ConfigureParentSources(modelBuilder);
            ConfigureLevelDefaults(modelBuilder);
            ConfigureRefinementSettings(modelBuilder);
            ConfigureSizingLog(modelBuilder);
            ConfigureReports(modelBuilder);
            ConfigureReportNotes(modelBuilder);
            ConfigureRefreshFindings(modelBuilder);
            ConfigureOrganisationStructure(modelBuilder);
        }

        private static void ConfigureOrganisationStructure(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrganisationStructureRecord>(entity =>
            {
                entity.ToTable("OrganisationStructures");
                entity.HasKey(structure => structure.Id);
                entity.Property(structure => structure.Id).ValueGeneratedNever();
                entity.Property(structure => structure.ConcurrencyToken).IsConcurrencyToken();
                entity.HasMany(structure => structure.Levels)
                    .WithOne()
                    .HasForeignKey(level => level.OrganisationStructureId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LevelRecord>(entity =>
            {
                entity.ToTable("Levels");
                entity.HasKey(level => level.Key);
                entity.Property(level => level.Key).ValueGeneratedNever();
                entity.Property(level => level.UnitSingular).IsRequired();
                entity.Property(level => level.UnitPlural).IsRequired();
                entity.Property(level => level.ItemSingular).IsRequired();
                entity.Property(level => level.ItemPlural).IsRequired();
            });

            modelBuilder.Entity<ConnectionMappingRecord>(entity =>
            {
                entity.ToTable("ConnectionMappings");
                entity.HasKey(mapping => mapping.ConnectionId);
                entity.Property(mapping => mapping.ConnectionId).ValueGeneratedNever();
                entity.HasOne<WorkTrackingSystemConnection>()
                    .WithMany()
                    .HasForeignKey(mapping => mapping.ConnectionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasMany(mapping => mapping.Levels)
                    .WithOne()
                    .HasForeignKey(level => level.ConnectionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ConnectionLevelMappingRecord>(entity =>
            {
                entity.ToTable("ConnectionLevelMappings");
                entity.HasKey(level => new { level.ConnectionId, level.LevelKey });
                entity.Property(level => level.Origin).IsRequired().HasDefaultValue(nameof(MappingOrigin.FilledFromUnits));
                entity.Property(level => level.ConcurrencyToken).IsConcurrencyToken();
            });

            modelBuilder.Entity<UnitTypeLossNotice>(entity =>
            {
                entity.ToTable("UnitTypeLossNotices");
                entity.HasKey(notice => notice.Id);
                entity.Property(notice => notice.StoredKind).IsRequired();
                entity.Property(notice => notice.LostType).IsRequired();
            });

            modelBuilder.Entity<ItemMovedAtUpgradeRecord>(entity =>
            {
                entity.ToTable("ItemsMovedAtUpgrade");
                entity.HasKey(moved => moved.Id);
                entity.Property(moved => moved.ItemReferenceId).IsRequired();
                entity.Property(moved => moved.ItemName).IsRequired();
                entity.Property(moved => moved.LostByName).IsRequired();
                entity.Property(moved => moved.HolderName).IsRequired();
            });

            modelBuilder.Entity<UpgradeNoteDismissalRecord>(entity =>
            {
                entity.ToTable("UpgradeNoteDismissals");
                entity.HasKey(dismissal => dismissal.Id);
                entity.Property(dismissal => dismissal.Type).IsRequired();
                entity.Property(dismissal => dismissal.NormalizedType).IsRequired();
                entity.HasIndex(dismissal => new { dismissal.ConnectionId, dismissal.NormalizedType }).IsUnique();
            });
        }

        // NULL means the owner follows, so it must stay NULL: read as an empty list it would turn "follow the
        // default" into "own, nothing". Bad text is deliberately not caught, because a repaired list would
        // quietly change where parents come from. The list is immutable, so a snapshot is the value itself.
        private static void ConfigureParentSources(ModelBuilder modelBuilder)
        {
            var converter = ParentSourcesConverter();
            var comparer = ParentSourcesComparer();

            modelBuilder.Entity<Unit>()
                .Property(unit => unit.ParentSources)
                .HasConversion(converter)
                .Metadata.SetValueComparer(comparer);

            modelBuilder.Entity<WorkTrackingSystemConnection>()
                .Property(connection => connection.ParentSourcesForTeams)
                .HasConversion(converter)
                .Metadata.SetValueComparer(comparer);

            modelBuilder.Entity<WorkTrackingSystemConnection>()
                .Property(connection => connection.ParentSourcesForPortfolios)
                .HasConversion(converter)
                .Metadata.SetValueComparer(comparer);
        }

        private static ValueConverter<ParentSources?, string?> ParentSourcesConverter()
            => new(
                list => list!.ToStoredText(),
                text => string.IsNullOrWhiteSpace(text) ? null : ParentSources.FromStoredText(text));

        private static ValueComparer<ParentSources?> ParentSourcesComparer()
            => new(
                (left, right) => (left == null ? null : left.ToStoredText()) == (right == null ? null : right.ToStoredText()),
                list => list == null ? 0 : list.ToStoredText().GetHashCode(),
                list => list);

        // One row per connection and level, owned by the connection so it is loaded, saved and deleted with it.
        private static void ConfigureLevelDefaults(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkTrackingSystemConnection>(connection =>
            {
                connection.OwnsMany(owner => owner.DefaultsByLevel, defaults =>
                {
                    defaults.ToTable("ConnectionLevelDefaults");
                    defaults.WithOwner().HasForeignKey("ConnectionId");
                    defaults.HasKey("ConnectionId", nameof(StoredLevelDefaults.LevelKey));
                    defaults.Property(stored => stored.LevelKey).ValueGeneratedNever();
                    defaults.Property(stored => stored.ConcurrencyToken).IsConcurrencyToken();
                    defaults.Property(stored => stored.ParentSources)
                        .HasConversion(ParentSourcesConverter())
                        .Metadata.SetValueComparer(ParentSourcesComparer());
                    defaults.Ignore(stored => stored.Level);
                    defaults.Ignore(stored => stored.Values);
                });
                connection.Navigation(owner => owner.DefaultsByLevel).UsePropertyAccessMode(PropertyAccessMode.Field);
            });
        }

        // A row written before findings were recorded holds no value at all, and reads back as having none.
        private static void ConfigureRefreshFindings(ModelBuilder modelBuilder)
        {
            var findingsConverter = new ValueConverter<List<RefreshFinding>?, string?>(
                v => JsonSerializer.Serialize(v, RefreshFindingsJson),
                v => ReadFindings(v!));

            var findingsComparer = new ValueComparer<List<RefreshFinding>?>(
                (c1, c2) => JsonSerializer.Serialize(c1, RefreshFindingsJson) == JsonSerializer.Serialize(c2, RefreshFindingsJson),
                c => JsonSerializer.Serialize(c, RefreshFindingsJson).GetHashCode(),
                c => JsonSerializer.Deserialize<List<RefreshFinding>>(JsonSerializer.Serialize(c, RefreshFindingsJson), RefreshFindingsJson));

            modelBuilder.Entity<RefreshLog>()
                .Property(log => log.Findings)
                .HasConversion(findingsConverter)
                .Metadata.SetValueComparer(findingsComparer);
        }

        /// <summary>
        /// A finding of a kind this release no longer knows is left out rather than failing the read: a kind can
        /// be retired once the refresh stops raising it, and a row an earlier build wrote must not take every
        /// other finding on it, or the whole Refresh History screen, down with it. A value that is not a list at
        /// all is a damaged row rather than an old one, and still fails the read.
        /// </summary>
        private static List<RefreshFinding>? ReadFindings(string stored)
        {
            var findings = JsonSerializer.Deserialize<List<JsonElement>>(stored, RefreshFindingsJson);

            return findings is null ? null : [.. findings.Select(AFindingThisReleaseKnows).OfType<RefreshFinding>()];
        }

        private static RefreshFinding? AFindingThisReleaseKnows(JsonElement element)
        {
            try
            {
                return element.Deserialize<RefreshFinding>(RefreshFindingsJson);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static void ConfigureReports(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Report>(entity =>
            {
                entity.HasKey(report => report.Id);

                // A report belongs to one unit on any level, named by level and number.
                entity.HasOne<Unit>()
                      .WithMany()
                      .HasForeignKey(report => new { report.OwnerLevelId, report.OwnerUnitId })
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(report => new { report.OwnerLevelId, report.OwnerUnitId });

                // The old owner columns are still written, so the release before still reads every report after a
                // rollback; it expects exactly one of them set.
                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_Reports_ExactlyOneOwner",
                    """("TeamId" IS NOT NULL AND "PortfolioId" IS NULL) OR ("TeamId" IS NULL AND "PortfolioId" IS NOT NULL)"""));

                entity.HasOne<Team>()
                      .WithMany()
                      .HasForeignKey(UnitLevelColumn.For(entity, nameof(Report.TeamId), LevelId.Team))
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<Portfolio>()
                      .WithMany()
                      .HasForeignKey(UnitLevelColumn.ForUpperUnit(entity, nameof(Report.PortfolioId)))
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Property(report => report.TemplateKey).IsRequired().HasMaxLength(Report.LongestTemplateKey);
                entity.Property(report => report.Name).IsRequired().HasMaxLength(Report.LongestName);
                entity.Property(report => report.ShownMetricKeysJson).IsRequired();
                entity.Property(report => report.TemplatePayloadJson).IsRequired();
                entity.Property(report => report.ConcurrencyToken).IsConcurrencyToken();
            });
        }

        private static void ConfigureReportNotes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ReportNote>(entity =>
            {
                entity.HasKey(note => note.Id);

                entity.HasOne<Report>()
                      .WithMany()
                      .HasForeignKey(note => note.ReportId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Removing somebody clears the link rather than their notes; the captured name keeps the note readable.
                entity.HasOne<UserProfile>()
                      .WithMany()
                      .HasForeignKey(note => note.AuthorUserProfileId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.Property(note => note.Text).IsRequired().HasMaxLength(ReportNote.LongestText);
                entity.HasIndex(note => note.ReportId);
            });
        }

        private static void ConfigureSizingLog(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SizingLogEntry>(entity =>
            {
                entity.HasKey(entry => entry.Id);

                entity.HasOne<Team>()
                      .WithMany()
                      .HasForeignKey(UnitLevelColumn.For(entity, nameof(SizingLogEntry.TeamId), LevelId.Team))
                      .OnDelete(DeleteBehavior.Cascade);

                // Removing somebody clears the link rather than their votes; the captured name keeps the
                // entry readable.
                entity.HasOne<UserProfile>()
                      .WithMany()
                      .HasForeignKey(entry => entry.VoterProfileId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.Property(entry => entry.WorkItemReferenceId).IsRequired();
                entity.Property(entry => entry.VoterKey).IsRequired();
                entity.Property(entry => entry.VoterDisplayName).IsRequired();
                entity.Property(entry => entry.Comment).HasMaxLength(SizingLogEntry.LongestComment);

                entity.HasIndex(entry => new { entry.TeamId, entry.WorkItemReferenceId, entry.Id });
            });
        }

        private static void ConfigureRefinementSettings(ModelBuilder modelBuilder)
        {
            var refinementSettingsConverter = new ValueConverter<RefinementSettings?, string>(
                v => JsonSerializer.Serialize(v, RefinementSettingsJson),
                v => JsonSerializer.Deserialize<RefinementSettings>(v, RefinementSettingsJson) ?? new RefinementSettings()
            );

            var refinementSettingsComparer = new ValueComparer<RefinementSettings?>(
                (c1, c2) => JsonSerializer.Serialize(c1, RefinementSettingsJson) == JsonSerializer.Serialize(c2, RefinementSettingsJson),
                c => JsonSerializer.Serialize(c, RefinementSettingsJson).GetHashCode(),
                c => JsonSerializer.Deserialize<RefinementSettings>(JsonSerializer.Serialize(c, RefinementSettingsJson), RefinementSettingsJson)!
            );

            modelBuilder.Entity<UnitRefinementSettingsRecord>(record =>
            {
                record.ToTable("UnitRefinementSettings");
                record.HasKey(r => r.TeamId);
                record.Property(r => r.TeamId).ValueGeneratedNever();
                record.Property(r => r.Settings)
                    .HasColumnName("RefinementSettings")
                    .HasConversion(refinementSettingsConverter)
                    .Metadata.SetValueComparer(refinementSettingsComparer);
                record.HasOne(r => r.Team).WithOne().HasForeignKey<UnitRefinementSettingsRecord>(UnitLevelColumn.For(record, nameof(UnitRefinementSettingsRecord.TeamId), LevelId.Team)).OnDelete(DeleteBehavior.Cascade);
            });
        }

        // Team and Portfolio are the units of the first two levels. They share one table keyed by level and number, told
        // apart by a kind column that only EF reads, and the database refuses a row whose kind and level disagree.
        private static void ConfigureUnits(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Unit>(unit =>
            {
                unit.ToTable("Units", table => table.HasCheckConstraint("CK_Units_KindIsTeamExactlyOnLevel1", """("Kind" = 'Team') = ("LevelId" = 1)"""));
                unit.HasKey(each => new { each.LevelId, each.Id });
                unit.Property(each => each.LevelId).ValueGeneratedNever();
                unit.Property(each => each.Id)
                    .ValueGeneratedOnAdd()
                    .HasValueGenerator<UnitNumberGenerator>()
                    .HasAnnotation("Npgsql:ValueGenerationStrategy", Npgsql.EntityFrameworkCore.PostgreSQL.Metadata.NpgsqlValueGenerationStrategy.None);
                unit.HasDiscriminator<string>("Kind")
                    .HasValue<Team>(nameof(Team))
                    .HasValue<Portfolio>(nameof(Portfolio));
            });

            modelBuilder.Entity<UnitCounter>(counter =>
            {
                counter.ToTable(UnitCounter.TableName);
                counter.HasKey(each => each.Id);
                counter.Property(each => each.Id).ValueGeneratedNever();
                counter.HasData(new UnitCounter());
            });
        }

        public override int SaveChanges()
        {
            logger.LogDebug("Saving Changes");
            PreprocessDataBeforeSave();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            logger.LogDebug("Saving Changes Async");
            PreprocessDataBeforeSave();
            return await SaveWithRetry(cancellationToken);
        }

        private async Task<int> SaveWithRetry(CancellationToken cancellationToken = default)
        {
            const int maxRetryCount = 3;
            int retryCount = 0;

            while (true)
            {
                try
                {
                    logger.LogDebug("Attempting to save changes, attempt {RetryCount}", retryCount + 1);
                    return await base.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException ex) when (retryCount < maxRetryCount && !InvolvesConcurrencyTokenEntity(ex))
                {
                    retryCount++;
                    logger.LogWarning(ex, "Concurrency exception occurred, retrying {RetryCount}/{MaxRetryCount}", retryCount, maxRetryCount);
                    foreach (var entry in ex.Entries)
                    {
                        // Refresh the original values to reflect the current values in the database
                        await entry.ReloadAsync(cancellationToken);
                    }
                }
                catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException && StagesAFirstConnectionMapping())
                {
                    if (await AnotherSaveStoredTheFirstConnectionMapping(cancellationToken))
                    {
                        throw new DbUpdateConcurrencyException(LostFirstConnectionMappingMessage, ex);
                    }

                    throw;
                }
            }
        }

        private const string LostFirstConnectionMappingMessage =
            "Another save wrote this connection's first item-type list while this one was running, so this save was not stored. "
            + "Reload the connection's settings and save again; the list now holds the other save's types.";

        // Two saves on a connection that has no item-type list yet both add its first row. The database refuses the
        // later one on the connection's key, which is the same lost race a changed list reports through its
        // concurrency token, so it is answered the same way: nothing of the later save is kept and the caller is told
        // that someone else changed the list first.
        private bool StagesAFirstConnectionMapping()
            => ChangeTracker.Entries<ConnectionMappingRecord>().Any(entry => entry.State == EntityState.Added);

        private async Task<bool> AnotherSaveStoredTheFirstConnectionMapping(CancellationToken cancellationToken)
        {
            var connectionIds = ChangeTracker.Entries<ConnectionMappingRecord>()
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => entry.Entity.ConnectionId)
                .ToList();

            try
            {
                return await ConnectionMappings.AsNoTracking().AnyAsync(mapping => connectionIds.Contains(mapping.ConnectionId), cancellationToken);
            }
            catch (DbException)
            {
                // The store cannot be asked, so the race cannot be told apart from another refusal; the original
                // refusal is the honest answer then.
                return false;
            }
        }

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken)
        {
            entity.ConcurrencyToken = Guid.NewGuid();

            Entry(entity)
                .Property(nameof(IConcurrencyTokenEntity.ConcurrencyToken))
                .OriginalValue = clientToken;
        }

        private static bool InvolvesConcurrencyTokenEntity(DbUpdateConcurrencyException exception)
        {
            return exception.Entries.Any(entry => entry.Entity is IConcurrencyTokenEntity or ConnectionLevelMappingRecord);
        }

        private void PreprocessDataBeforeSave()
        {
            logger.LogDebug("Preprocessing data before save");
            RegenerateConcurrencyTokens();
            EncryptSecrets();
        }

        private void RegenerateConcurrencyTokens()
        {
            foreach (var entry in ChangeTracker.Entries<IConcurrencyTokenEntity>()
                .Where(e => e.State == EntityState.Added))
            {
                entry.Entity.ConcurrencyToken = Guid.NewGuid();
            }
        }

        private void EncryptSecrets()
        {
            logger.LogDebug("Encrypting secrets");
            foreach (var option in ChangeTracker.Entries<WorkTrackingSystemConnectionOption>()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                .Select(e => e.Entity)
                .Where(option => option.IsSecret && NeedsProtecting(option.Value)))
            {
                option.Value = cryptoService.Encrypt(option.Value);
                logger.LogDebug("Encrypted secret for option {OptionId}", option.Id);
            }

            foreach (var entry in ChangeTracker.Entries<OAuthCredential>()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified))
            {
                EncryptOAuthTokens(entry);
            }
        }

        private void EncryptOAuthTokens(EntityEntry<OAuthCredential> entry)
        {
            var credential = entry.Entity;

            if ((entry.State == EntityState.Added || entry.Property(c => c.AccessToken).IsModified) && NeedsProtecting(credential.AccessToken))
            {
                credential.AccessToken = cryptoService.Encrypt(credential.AccessToken);
            }

            if ((entry.State == EntityState.Added || entry.Property(c => c.RefreshToken).IsModified) && NeedsProtecting(credential.RefreshToken))
            {
                credential.RefreshToken = cryptoService.Encrypt(credential.RefreshToken);
            }

            logger.LogDebug("Encrypted OAuth tokens for credential {CredentialId}", credential.Id);
        }

        // Saving a connection hands back every secret it holds, including the ones nobody retyped, so a
        // value that is already protected must not be encrypted a second time and the real secret buried
        // under a layer no reader ever unwraps. The question is answered by actually reading the value
        // rather than by matching the text it starts with.
        //
        // The one value that must be left alone is an envelope naming a key this instance does not hold.
        // That is the credential, encrypted under a key that exists somewhere, and restoring the key store
        // it belongs to brings it back - which is exactly what an operator is told to do when a start finds
        // it cannot read what is stored. Encrypting it here wraps ciphertext nobody can read inside
        // ciphertext they can, destroying the only copy and reporting the row as healthy from then on.
        //
        // Anything else that cannot be read is not known to be a secret at all: a value that merely has the
        // shape of the format this version replaced may equally be a credential somebody typed in. Leaving
        // that unprotected is the worse of the two mistakes, so it is still encrypted.
        private bool NeedsProtecting(string storedValue)
        {
            var secret = cryptoService.Read(storedValue);

            return secret is not { State: SecretState.Envelope }
                && secret is not { State: SecretState.Unreadable, KeyId: not null };
        }

    }
}
