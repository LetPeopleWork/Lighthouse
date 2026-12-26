using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Reports.Adapters.Persistence
{
    public class ReportRepository(LighthouseAppContext context) : IReportReader, IReportWriter, IReportNoteStore
    {
        bool IReportNoteStore.ReportExists(ReportOwner owner, int reportId)
            => OwnedBy(owner).Any(report => report.Id == reportId);

        IReadOnlyList<ReportNote> IReportNoteStore.NotesNewestFirst(ReportOwner owner, int reportId)
            => [.. context.ReportNotes.AsNoTracking()
                .Where(note => note.ReportId == reportId && OwnedBy(owner).Any(report => report.Id == reportId))
                .OrderByDescending(note => note.CreatedAt)
                .ThenByDescending(note => note.Id)];

        void IReportNoteStore.Add(ReportNote note) => context.ReportNotes.Add(note);

        Task IReportNoteStore.Save() => context.SaveChangesAsync();

        ReportNote? IReportNoteStore.FindForEdit(ReportOwner owner, int reportId, int noteId)
            => context.ReportNotes
                .SingleOrDefault(note => note.Id == noteId && note.ReportId == reportId && OwnedBy(owner).Any(report => report.Id == reportId));

        void IReportNoteStore.Remove(ReportNote note) => context.ReportNotes.Remove(note);

        async Task<bool> IReportNoteStore.TrySave()
        {
            var changed = context.ChangeTracker.Entries<ReportNote>()
                .Where(entry => entry.State == EntityState.Modified)
                .ToList();

            try
            {
                await context.SaveChangesAsync();

                // The context retries a save that found no row to update by reloading the entity, and reloading
                // a row that is gone detaches it, so a change to a deleted note ends as a save of nothing.
                return changed.All(entry => entry.State != EntityState.Detached);
            }
            catch (DbUpdateConcurrencyException conflict)
            {
                // Somebody else deleted the note between reading it and saving.
                foreach (var entry in conflict.Entries)
                {
                    entry.State = EntityState.Detached;
                }

                return false;
            }
        }

        public Report? GetForOwner(ReportOwner owner, int reportId)
            => OwnedBy(owner).AsNoTracking().SingleOrDefault(report => report.Id == reportId);

        public IReadOnlyList<Report> ListForOwner(ReportOwner owner)
            => [.. OwnedBy(owner).AsNoTracking().OrderBy(report => report.Id)];

        public IReadOnlyList<Report> ListForOwners(IReadOnlyCollection<ReportOwner> owners)
        {
            var unitNumbers = owners.Select(owner => owner.Unit.Number).Distinct().ToList();
            var wanted = owners.ToHashSet();

            return [.. context.Reports.AsNoTracking()
                .Where(report => unitNumbers.Contains(report.OwnerUnitId))
                .OrderBy(report => report.Id)
                .AsEnumerable()
                .Where(report => wanted.Contains(report.OwnedBy()))];
        }

        public ReportOwner? OwnerOf(int reportId)
        {
            var owner = context.Reports.AsNoTracking()
                .Where(report => report.Id == reportId)
                .Select(report => new Report { OwnerLevelId = report.OwnerLevelId, OwnerUnitId = report.OwnerUnitId })
                .SingleOrDefault();

            return owner?.OwnedBy();
        }

        public int CountOfTemplate(ReportOwner owner, string templateKey)
            => OwnedBy(owner).Count(report => report.TemplateKey == templateKey);

        public void Add(Report report)
        {
            var entry = context.Reports.Add(report);
            if (report.PortfolioId is not null)
            {
                // The old Portfolio column keeps its unit's level in a column of its own, which otherwise defaults to the level above the Teams.
                entry.Property(UnitLevelColumn.LevelColumnOf(nameof(Report.PortfolioId))).CurrentValue = report.OwnerLevelId;
            }
        }

        public Report? FindForEdit(ReportOwner owner, int reportId) => Tracked(owner, reportId);

        public void ExpectUnchangedSince(Report report, Guid concurrencyToken) => context.ApplyConcurrencyTokenForEdit(report, concurrencyToken);

        public Report? Remove(ReportOwner owner, int reportId)
        {
            var report = Tracked(owner, reportId);
            if (report is not null)
            {
                context.Reports.Remove(report);
            }

            return report;
        }

        public async Task Save()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // A change that lost against somebody else's must not be written again by the next save of the same request.
                DiscardPendingChanges();
                throw;
            }
        }

        public void DiscardPendingChanges()
        {
            foreach (var entry in context.ChangeTracker.Entries<Report>().Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList())
            {
                // Not set back to unchanged: a refused edit left its outdated token on the report, and the next change to it
                // would be refused for that token too. The next read brings the report as it is stored.
                entry.State = EntityState.Detached;
            }
        }

        private Report? Tracked(ReportOwner owner, int reportId)
            => OwnedBy(owner).SingleOrDefault(report => report.Id == reportId);

        private IQueryable<Report> OwnedBy(ReportOwner owner)
            => context.Reports.Where(report => report.OwnerLevelId == owner.Unit.Level.Id && report.OwnerUnitId == owner.Unit.Number);
    }
}
