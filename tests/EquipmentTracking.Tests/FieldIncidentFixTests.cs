using System.Security.Cryptography;
using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using Microsoft.Data.Sqlite;

namespace EquipmentTracking.Tests;

/// <summary>
/// Regression tests for the 2026-12 field incident: OneDrive Known Folder Move
/// relocated the records folder, a few hand-deleted records blocked every
/// scheduled backup for months, and each failed attempt leaked SQLite sidecars.
/// All data here is synthetic.
/// </summary>
public sealed class FieldIncidentFixTests
{
    [Fact]
    public void MapToCurrentRecordsRootKeepsTheRelativeLocation()
    {
        var root = Path.Combine(Path.GetTempPath(), "etp-map", "OneDrive", "Documents", "Equipment Tracking", "Completed 1297s");
        var stored = @"C:\Users\Tech\Documents\Equipment Tracking\Completed 1297s\Archived 1297s\58-sow\SYNTHETIC-1297-CLOSED.pdf";

        var mapped = DatabaseService.MapToCurrentRecordsRoot(stored, root);

        Assert.Equal(
            Path.Combine(root, "Archived 1297s", "58-sow", "SYNTHETIC-1297-CLOSED.pdf"),
            mapped);
    }

    [Theory]
    [InlineData(@"C:\Elsewhere\record.pdf")]
    [InlineData(@"C:\Docs\Completed 1297s")]
    [InlineData(@"C:\Docs\Completed 1297s\..\..\escape.pdf")]
    public void MapToCurrentRecordsRootRejectsPathsOutsideTheRecordsFolder(string stored)
    {
        var root = Path.Combine(Path.GetTempPath(), "etp-map", "Completed 1297s");

        Assert.Null(DatabaseService.MapToCurrentRecordsRoot(stored, root));
    }

    [Fact]
    public async Task StartupRelinksMovedRecordsAndRefusesChangedSignedFiles()
    {
        SQLitePCL.Batteries_V2.Init();
        var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new AppPaths(Path.Combine(folder, "data"));
            var logger = new FileLogger(paths);
            var backups = new BackupService(paths, logger);
            var database = new DatabaseService(paths, logger, backups);
            await database.InitializeAsync(createAutomaticBackup: false);

            var oldRoot = Path.Combine(folder, "Documents", "Equipment Tracking", "Completed 1297s");
            var newRoot = Path.Combine(folder, "OneDrive", "Documents", "Equipment Tracking", "Completed 1297s");
            Directory.CreateDirectory(Path.Combine(newRoot, "Original Signed Intake", "58-sow"));

            const string relativeWorking = "SYNTHETIC-1297.pdf";
            var relativeIntake = Path.Combine("Original Signed Intake", "58-sow", "SYNTHETIC-intake.pdf");
            var relativeChanged = Path.Combine("Original Signed Intake", "58-sow", "SYNTHETIC-changed.pdf");
            await File.WriteAllTextAsync(Path.Combine(newRoot, relativeWorking), "working-edited-later");
            await File.WriteAllTextAsync(Path.Combine(newRoot, relativeIntake), "signed-intake");
            await File.WriteAllTextAsync(Path.Combine(newRoot, relativeChanged), "overwritten-after-signing");

            await InsertTransactionAsync(database, "TX-SYNTH-MOVED", Path.Combine(oldRoot, relativeWorking));
            await database.RecordFileArtifactAsync(
                "TX-SYNTH-MOVED", "WorkingStatusCopy", Path.Combine(oldRoot, relativeWorking), Sha("working-original"), 16);
            await database.RecordFileArtifactAsync(
                "TX-SYNTH-MOVED", "OriginalSignedIntake", Path.Combine(oldRoot, relativeIntake), Sha("signed-intake"), 13);
            await InsertTransactionAsync(database, "TX-SYNTH-CHANGED", Path.Combine(oldRoot, relativeChanged));
            await database.RecordFileArtifactAsync(
                "TX-SYNTH-CHANGED", "OriginalSignedIntake", Path.Combine(oldRoot, relativeChanged), Sha("signed-original"), 15);

            var result = await database.RelinkMovedRecordPathsAsync(newRoot);

            Assert.Equal(2, result.RelinkedPathCount);
            Assert.Single(result.RejectedCandidates);
            Assert.Equal([Path.Combine(oldRoot, relativeChanged)], result.MissingRecordPaths);

            var moved = await database.GetTransactionByIdAsync("TX-SYNTH-MOVED");
            Assert.Equal(Path.Combine(newRoot, relativeWorking), moved!.PdfPath);
            var artifacts = await database.GetFileArtifactsAsync("TX-SYNTH-MOVED");
            Assert.All(artifacts, artifact => Assert.StartsWith(newRoot, artifact.Path, StringComparison.OrdinalIgnoreCase));

            var changed = await database.GetTransactionByIdAsync("TX-SYNTH-CHANGED");
            Assert.Equal(Path.Combine(oldRoot, relativeChanged), changed!.PdfPath);

            await using var connection = new SqliteConnection($"Data Source={paths.DatabasePath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Audit WHERE Action='RecordPathRelinked' AND TransactionId='TX-SYNTH-MOVED';";
            Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);

            var second = await database.RelinkMovedRecordPathsAsync(newRoot);
            Assert.Equal(0, second.RelinkedPathCount);
        }
        finally
        {
            Cleanup(folder);
        }
    }

    [Fact]
    public async Task FailedScheduledBackupLeavesNoTemporaryDatabaseFiles()
    {
        SQLitePCL.Batteries_V2.Init();
        var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new AppPaths(Path.Combine(folder, "data"));
            var logger = new FileLogger(paths);
            var backups = new BackupService(paths, logger);
            var database = new DatabaseService(paths, logger, backups);
            await database.InitializeAsync(createAutomaticBackup: false);
            var records = Path.Combine(folder, "records");
            var scheduled = Path.Combine(folder, "scheduled");
            Directory.CreateDirectory(records);
            await InsertTransactionAsync(database, "TX-SYNTH-MISSING", Path.Combine(records, "missing.pdf"));

            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                backups.CreateScheduledFullBackupAsync(scheduled, records, DatabaseService.CurrentSchemaVersion));

            Assert.Empty(Directory.GetFiles(scheduled));
        }
        finally
        {
            Cleanup(folder);
        }
    }

    [Fact]
    public void StartupCleanupRemovesOnlyOrphanedTemporaryDatabaseSidecars()
    {
        var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var old = DateTime.UtcNow.AddDays(-2);
            string Create(string name, DateTime writeTimeUtc)
            {
                var path = Path.Combine(folder, name);
                File.WriteAllText(path, string.Empty);
                File.SetLastWriteTimeUtc(path, writeTimeUtc);
                return path;
            }

            var orphanWal = Create($".{Guid.NewGuid():N}.db-wal", old);
            var orphanShm = Create($".backup-verify-{Guid.NewGuid():N}.db-shm", old);
            var activeId = Guid.NewGuid().ToString("N");
            var activeDatabase = Create($".{activeId}.db", old);
            var activeWal = Create($".{activeId}.db-wal", old);
            var fresh = Create($".{Guid.NewGuid():N}.db-shm", DateTime.UtcNow);
            var appWal = Create("equipment-tracking.db-wal", old);
            var unrelated = Create(".notes.db-wal", old);

            var removed = MaintenanceService.CleanupOrphanedDatabaseSidecars(folder, DateTime.UtcNow.AddHours(-1));

            Assert.Equal(2, removed);
            Assert.False(File.Exists(orphanWal));
            Assert.False(File.Exists(orphanShm));
            Assert.True(File.Exists(activeDatabase));
            Assert.True(File.Exists(activeWal));
            Assert.True(File.Exists(fresh));
            Assert.True(File.Exists(appWal));
            Assert.True(File.Exists(unrelated));
        }
        finally
        {
            Cleanup(folder);
        }
    }

    [Theory]
    [InlineData(0x00000420u, 0x9000001Au, true)]   // Archive | ReparsePoint, cloud tag
    [InlineData(0x00000420u, 0x9000201Au, true)]   // OneDrive's CLOUD_2 tag seen on the laptop
    [InlineData(0x00000420u, 0xA000000Cu, false)]  // symbolic link
    [InlineData(0x00000420u, 0xA0000003u, false)]  // junction / mount point
    [InlineData(0x00001420u, 0x9000201Au, false)]  // Offline
    [InlineData(0x00400420u, 0x9000201Au, false)]  // RecallOnDataAccess (online-only)
    [InlineData(0x00040420u, 0x9000201Au, false)]  // RecallOnOpen
    [InlineData(0x00000430u, 0x9000201Au, false)]  // directory
    [InlineData(0x00000020u, 0x9000201Au, false)]  // not a reparse point
    public void OnlyFullyLocalCloudFilesAreAcceptedAsRecordFiles(uint attributes, uint tag, bool expected)
    {
        Assert.Equal(expected, CloudFileTag.IsFullyLocalCloudFile(attributes, tag));
    }

    [Fact]
    public void BackupAttentionStaysUntilABackupSucceeds()
    {
        var failedAt = new DateTimeOffset(2026, 12, 7, 16, 51, 0, TimeSpan.FromHours(-7));
        var neverSucceeded = new BackupScheduleState
        {
            LastFailureAt = failedAt,
            LastFailure = "An official 1297 record referenced by the database is missing."
        };
        var succeededBefore = new BackupScheduleState
        {
            LastFailureAt = failedAt,
            LastFailure = "Synthetic failure.",
            LastSuccessfulBackupAt = failedAt.AddMonths(-4)
        };
        var succeededAfter = new BackupScheduleState
        {
            LastFailureAt = failedAt,
            LastSuccessfulBackupAt = failedAt.AddMinutes(15)
        };

        Assert.Contains("No scheduled backup has completed", ScheduledBackupService.BuildAttentionMessage(true, neverSucceeded));
        Assert.Contains("referenced by the database is missing", ScheduledBackupService.BuildAttentionMessage(true, neverSucceeded));
        Assert.Contains("Last successful backup", ScheduledBackupService.BuildAttentionMessage(true, succeededBefore));
        Assert.Equal(string.Empty, ScheduledBackupService.BuildAttentionMessage(true, succeededAfter));
        Assert.Equal(string.Empty, ScheduledBackupService.BuildAttentionMessage(false, neverSucceeded));
        Assert.Equal(string.Empty, ScheduledBackupService.BuildAttentionMessage(true, new BackupScheduleState()));
    }

    private static async Task InsertTransactionAsync(DatabaseService database, string id, string pdfPath)
    {
        Assert.True(await database.InsertTransactionAsync(new EquipmentTransaction
        {
            Id = id,
            Customer = new CustomerIdentity
            {
                FirstName = "Synthetic",
                LastName = "Record",
                OriginalName = "SYNTHETIC.RECORD"
            },
            IssuedAt = DateTimeOffset.Now,
            CreatedAt = DateTimeOffset.Now,
            PdfPath = pdfPath
        }));
    }

    private static string Sha(string text) =>
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    private static void Cleanup(string folder)
    {
        SqliteConnection.ClearAllPools();
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch
        {
        }
    }
}
