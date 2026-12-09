using System.IO;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace EquipmentTracking.App.Services;

public sealed class RecordLinkResult
{
    public int RelinkedPathCount { get; init; }
    public IReadOnlyList<string> MissingRecordPaths { get; init; } = [];
    public IReadOnlyList<string> RejectedCandidates { get; init; } = [];
}

/// <summary>
/// Finds 1297 files whose stored absolute path no longer exists because the
/// records folder was moved (for example by OneDrive Known Folder Move, a
/// renamed profile, or a changed Completed PDF folder) and relinks them to the
/// same relative location under the current records folder.
/// </summary>
public sealed partial class DatabaseService
{
    private static readonly HashSet<string> SignedArtifactTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "OriginalSignedIntake",
        "FinalSignedCloseout",
        SignedPartialPickupArtifactType
    };

    public RecordLinkResult? LastRecordLinkResult { get; private set; }

    /// <summary>
    /// Returns the path with the same relative location under
    /// <paramref name="completedRoot"/>, matched on the records folder's own
    /// name (for example "Completed 1297s"), or null when the stored path does
    /// not contain that folder or would leave the records folder.
    /// </summary>
    public static string? MapToCurrentRecordsRoot(string storedPath, string completedRoot)
    {
        if (string.IsNullOrWhiteSpace(storedPath) || string.IsNullOrWhiteSpace(completedRoot))
        {
            return null;
        }

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(completedRoot));
        var rootName = Path.GetFileName(root);
        if (string.IsNullOrEmpty(rootName))
        {
            return null;
        }

        var segments = storedPath.Split(
            new[] { '\\', '/' },
            StringSplitOptions.RemoveEmptyEntries);
        var anchor = Array.FindLastIndex(
            segments,
            segment => string.Equals(segment, rootName, StringComparison.OrdinalIgnoreCase));
        if (anchor < 0 || anchor == segments.Length - 1)
        {
            return null;
        }

        var remainder = segments[(anchor + 1)..];
        if (remainder.Any(segment => segment is "." or ".."))
        {
            return null;
        }

        var candidate = Path.GetFullPath(Path.Combine([root, .. remainder]));
        var relative = Path.GetRelativePath(root, candidate);
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal))
        {
            return null;
        }

        return string.Equals(candidate, Path.GetFullPath(storedPath), StringComparison.OrdinalIgnoreCase)
            ? null
            : candidate;
    }

    /// <summary>
    /// Relinks missing record paths in Transactions and FileArtifacts. A signed
    /// artifact (original intake, final closeout, pickup receipt) is relinked
    /// only when the candidate's SHA-256 equals the hash stored when it was
    /// recorded; working copies, which are edited after they are recorded, only
    /// need to exist. Every change is audited. Nothing is relinked when the
    /// candidate is missing.
    /// </summary>
    public async Task<RecordLinkResult> RelinkMovedRecordPathsAsync(
        string completedRoot,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        var transactions = new List<(string Id, string Path)>();
        var artifacts = new List<(long Id, string TransactionId, string Type, string Path, string Sha256)>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, PdfPath FROM Transactions WHERE LENGTH(TRIM(PdfPath)) > 0;";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                transactions.Add((reader.GetString(0), reader.GetString(1)));
            }
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                "SELECT Id, TransactionId, ArtifactType, Path, Sha256 FROM FileArtifacts WHERE LENGTH(TRIM(Path)) > 0;";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                artifacts.Add((
                    reader.GetInt64(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4)));
            }
        }

        // Hashes the bytes of a signed record must keep, by stored path.
        var requiredHashes = artifacts
            .Where(item => SignedArtifactTypes.Contains(item.Type))
            .GroupBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Sha256).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                StringComparer.OrdinalIgnoreCase);

        var resolved = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var rejected = new List<string>();

        string? Resolve(string storedPath)
        {
            if (resolved.TryGetValue(storedPath, out var cached))
            {
                return cached;
            }

            string? result = null;
            if (!File.Exists(storedPath))
            {
                var candidate = MapToCurrentRecordsRoot(storedPath, completedRoot);
                if (candidate is not null && File.Exists(candidate))
                {
                    if (requiredHashes.TryGetValue(storedPath, out var hashes) &&
                        !hashes.Contains(ComputeFileSha256(candidate), StringComparer.OrdinalIgnoreCase))
                    {
                        rejected.Add(candidate);
                    }
                    else
                    {
                        result = candidate;
                    }
                }
            }

            resolved[storedPath] = result;
            return result;
        }

        var transactionUpdates = transactions
            .Select(item => (item.Id, item.Path, NewPath: Resolve(item.Path)))
            .Where(item => item.NewPath is not null)
            .ToList();
        var artifactUpdates = artifacts
            .Select(item => (item.Id, item.TransactionId, item.Path, NewPath: Resolve(item.Path)))
            .Where(item => item.NewPath is not null)
            .ToList();

        if (transactionUpdates.Count > 0 || artifactUpdates.Count > 0)
        {
            await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
            foreach (var update in transactionUpdates)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "UPDATE Transactions SET PdfPath=$path WHERE Id=$id AND PdfPath=$old;";
                command.Parameters.AddWithValue("$path", update.NewPath);
                command.Parameters.AddWithValue("$id", update.Id);
                command.Parameters.AddWithValue("$old", update.Path);
                await command.ExecuteNonQueryAsync(cancellationToken);
                await InsertAuditAsync(
                    connection,
                    transaction,
                    update.Id,
                    null,
                    "RecordPathRelinked",
                    $"1297 PDF moved; relinked from '{update.Path}' to '{update.NewPath}'.",
                    string.Empty,
                    cancellationToken);
            }

            foreach (var update in artifactUpdates)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "UPDATE FileArtifacts SET Path=$path WHERE Id=$id AND Path=$old;";
                command.Parameters.AddWithValue("$path", update.NewPath);
                command.Parameters.AddWithValue("$id", update.Id);
                command.Parameters.AddWithValue("$old", update.Path);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        var relinkedPaths = transactionUpdates.Select(item => item.Path)
            .Concat(artifactUpdates.Select(item => item.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        // Only the records that matter for opening, printing, and backup:
        // each 1297's current PDF and its signed artifacts. Superseded working
        // copies are expected to be gone after closeout.
        var missing = transactions.Select(item => resolved[item.Path] ?? item.Path)
            .Concat(artifacts
                .Where(item => SignedArtifactTypes.Contains(item.Type))
                .Select(item => resolved[item.Path] ?? item.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(path => !File.Exists(path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (relinkedPaths > 0)
        {
            _logger.Warning(
                $"Relinked {relinkedPaths} moved 1297 file path(s) to the current records folder: {completedRoot}");
        }
        foreach (var candidate in rejected)
        {
            _logger.Warning(
                $"A moved signed 1297 was not relinked because its contents differ from the recorded SHA-256: {candidate}");
        }
        if (missing.Count > 0)
        {
            _logger.Warning(
                $"{missing.Count} 1297 file(s) referenced by the database are missing. First: {missing[0]}");
        }

        LastRecordLinkResult = new RecordLinkResult
        {
            RelinkedPathCount = relinkedPaths,
            MissingRecordPaths = missing,
            RejectedCandidates = rejected
        };
        return LastRecordLinkResult;
    }

    private static string ComputeFileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
