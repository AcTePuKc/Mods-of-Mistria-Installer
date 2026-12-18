using System.IO.Compression;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Garethp.ModsOfMistriaInstallerLib.Lang;
using Garethp.ModsOfMistriaInstallerLib.Utils;
using Tomlyn;
using Tomlyn.Model;

namespace Garethp.ModsOfMistriaInstallerLib.Store;

public sealed record InstalledModState(string Id, string Version);

public sealed record RecordedInstallState(
    IReadOnlyList<InstalledModState> Mods,
    string PristineSha256,
    string GeneratedLiveSha256,
    DateTimeOffset? InstalledAtUtc);

public enum ForeignArchiveRecoveryStatus
{
    NotRequired,
    Recoverable,
    Blocked
}

public sealed record ForeignArchiveRecoveryAssessment(
    ForeignArchiveRecoveryStatus Status,
    string? LiveSha256,
    string? BackupSha256,
    string Reason);

// Owns the assets.zip transaction. The live archive is never opened for
// writing: every install is rebuilt from a verified pristine archive into a
// same-directory temporary archive and published only after validation.
public class AssetsStore(string fomLocation)
{
    private ZipArchive? _archive;
    private StreamingZipFileModifier? _streamingModifier;
    private string? _temporaryPath;

    public string LivePath { get; } = Path.Combine(fomLocation, "assets.zip");
    public string BackupPath { get; } = Path.Combine(fomLocation, "assets.bak.zip");
    public string TemporaryPath { get; } = Path.Combine(fomLocation, "assets.momi.tmp.zip");
    public string StatePath { get; } = Path.Combine(fomLocation, "assets.momi.state.toml");
    public string PendingStatePath { get; } = Path.Combine(fomLocation, "assets.momi.pending-state.json");
    private string? GameExecutablePath => GameExecutableLocator.Find(fomLocation);

    private enum LiveState { Absent, Unmarked, Marked, Unreadable }

    public void EnsureBackup()
    {
        RecoverPendingStateCommit();
        var backupHash = EnsureReadableBackup();
        var backupUsesLegacyLayout = backupHash is not null && UsesLegacyArchiveLayout(BackupPath);
        var state = ReadState();
        var liveState = ReadLiveState();

        if (state is not null && backupHash is null)
            throw new InvalidOperationException(string.Format(Resources.CoreStoreBackupMissing, LivePath, BackupPath));

        if (state is not null && backupHash != state.PristineSha256)
            throw new InvalidOperationException("The MOMI state file does not match the verified pristine archive; the backup was preserved.");

        if (liveState == LiveState.Absent)
        {
            if (backupHash is null)
                throw new FileNotFoundException(string.Format(Resources.CoreStoreNoArchives, LivePath, BackupPath), LivePath);
            return;
        }

        if (liveState == LiveState.Unreadable)
        {
            if (backupHash is null)
                throw new InvalidOperationException(string.Format(Resources.CoreStoreUnreadableNoBackup, LivePath, BackupPath));
            return;
        }

        var liveHash = Sha256File(LivePath);
        if (state is not null)
        {
            if (liveHash == state.GeneratedLiveSha256 || liveHash == state.PristineSha256)
                return;

            // Steam can replace assets.zip while leaving MOMI's state file and
            // old pristine backup behind. A valid, unmarked archive plus a
            // changed game executable is strong evidence of a game update.
            // Adopt it as the new pristine source without trusting arbitrary
            // external edits to assets.zip.
            if (liveState == LiveState.Unmarked && (backupUsesLegacyLayout || IsGameUpdate(state)))
            {
                AdoptVanillaUpdate(liveHash);
                return;
            }

            throw UnknownLiveArchive(liveHash, state);
        }

        // Legacy installs have no state file. An unmarked live archive is the
        // only safe legacy signal that it is vanilla; establish the backup.
        // Once state exists, the branch above refuses to overwrite a verified
        // pristine archive merely because manifest.toml is absent.
        if (liveState == LiveState.Unmarked)
        {
            CopyVerified(LivePath, BackupPath);
            return;
        }

        if (backupHash is null)
            throw new InvalidOperationException(string.Format(Resources.CoreStoreBackupMissing, LivePath, BackupPath));
    }

    public IFileModifier BeginRebuild()
    {
        // A failed state publication can leave a fully replaced assets.zip plus its durable
        // journal in this very store instance. Recover it before doing anything that could
        // overwrite the journal for the next transaction.
        RecoverPendingStateCommit();
        EnsureReadableBackup();
        Abort();

        try
        {
            if (IsTruthy(Environment.GetEnvironmentVariable("AIM_DIAGNOSTICS_STREAMING_REBUILD")))
            {
                SafeDelete(TemporaryPath);
                _temporaryPath = TemporaryPath;
                _streamingModifier = new StreamingZipFileModifier(BackupPath, TemporaryPath);
                return _streamingModifier;
            }

            File.Copy(BackupPath, TemporaryPath, true);
            _temporaryPath = TemporaryPath;
            _archive = ZipFile.Open(TemporaryPath, ZipArchiveMode.Update);
            return new ZipFileModifier(_archive);
        }
        catch (IOException exception) when (exception is not FileNotFoundException)
        {
            Abort();
            throw new IOException(string.Format(Resources.CoreStoreRebuildFailed, LivePath), exception);
        }
    }

    public void Commit() => Commit([]);

    public void Commit(IEnumerable<InstalledModState> installedMods)
    {
        if ((_archive is null && _streamingModifier is null) || _temporaryPath is null)
            throw new InvalidOperationException("Commit without BeginRebuild");

        var commitStopwatch = Stopwatch.StartNew();
        var livePublished = false;
        try
        {
            StoreDiagnosticSnapshot("before archive close");
            if (_streamingModifier is not null)
            {
                _streamingModifier.FinalizeArchive();
                _streamingModifier = null;
            }
            else
            {
                _archive!.Dispose();
                _archive = null;
            }
            StoreDiagnostic($"Commit: archive closed at {commitStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after archive close");

            var validationStopwatch = Stopwatch.StartNew();
            StoreDiagnosticSnapshot("before archive validation");
            ValidateArchive(_temporaryPath);
            validationStopwatch.Stop();
            StoreDiagnostic($"Commit: archive validation={validationStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after archive validation");

            var pristineHashStopwatch = Stopwatch.StartNew();
            StoreDiagnosticSnapshot("before pristine SHA-256");
            var pristineHash = Sha256File(BackupPath);
            pristineHashStopwatch.Stop();
            StoreDiagnostic($"Commit: pristine SHA-256={pristineHashStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after pristine SHA-256");

            var generatedHashStopwatch = Stopwatch.StartNew();
            StoreDiagnosticSnapshot("before generated SHA-256");
            var generatedHash = Sha256File(_temporaryPath);
            generatedHashStopwatch.Stop();
            StoreDiagnostic($"Commit: generated SHA-256={generatedHashStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after generated SHA-256");

            var stateText = SerializeState(pristineHash, generatedHash, installedMods);
            Toml.ParseToml(stateText);
            var stateTemp = StatePath + ".tmp";
            SafeDelete(stateTemp);
            WriteExclusiveReplacement(stateTemp, stateText);
            WritePendingStateCommit(generatedHash, stateText);
            StoreDiagnostic($"Commit: state prepared at {commitStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after state prepared");

            var liveReplaceStopwatch = Stopwatch.StartNew();
            StoreDiagnosticSnapshot("before live archive replacement");
            AtomicReplace(_temporaryPath, LivePath);
            liveReplaceStopwatch.Stop();
            livePublished = true;
            _temporaryPath = null;
            StoreDiagnostic($"Commit: live archive replacement={liveReplaceStopwatch.ElapsedMilliseconds} ms");
            StoreDiagnosticSnapshot("after live archive replacement");

            var stateReplaceStopwatch = Stopwatch.StartNew();
            PublishState(stateTemp, StatePath);
            SafeDelete(PendingStatePath);
            stateReplaceStopwatch.Stop();
            commitStopwatch.Stop();
            StoreDiagnostic($"Commit: state replacement={stateReplaceStopwatch.ElapsedMilliseconds} ms, total={commitStopwatch.ElapsedMilliseconds} ms");
        }
        catch (IOException exception) when (_archive is null)
        {
            CleanupTemporary();
            SafeDelete(StatePath + ".tmp");
            if (livePublished)
                throw new IOException(
                    Resources.CoreStoreStatePublicationFailed,
                    exception);
            throw new IOException(string.Format(Resources.CoreStoreFlushFailed, LivePath), exception);
        }
        catch
        {
            Abort();
            SafeDelete(StatePath + ".tmp");
            throw;
        }
    }

    public void Abort()
    {
        try { _archive?.Dispose(); } catch { /* best effort; live is untouched */ }
        try { _streamingModifier?.Abort(); } catch { /* best effort; live is untouched */ }
        _archive = null;
        _streamingModifier = null;
        CleanupTemporary();
    }

    public bool Uninstall()
    {
        RecoverPendingStateCommit();
        var backupHash = EnsureReadableBackup();
        var backupUsesLegacyLayout = backupHash is not null && UsesLegacyArchiveLayout(BackupPath);
        var state = ReadState();
        var liveState = ReadLiveState();

        // Uninstall can be the first operation after Steam updated the game.
        // Bring the pristine source forward before comparing the old state;
        // otherwise a harmless vanilla update would be reported as a damaged
        // or externally modified installation.
        if (state is not null && backupHash is not null &&
            liveState == LiveState.Unmarked && File.Exists(LivePath))
        {
            var currentLiveHash = Sha256File(LivePath);
            if (currentLiveHash != state.GeneratedLiveSha256 &&
                currentLiveHash != state.PristineSha256 && (backupUsesLegacyLayout || IsGameUpdate(state)))
            {
                AdoptVanillaUpdate(currentLiveHash);
                backupHash = currentLiveHash;
                state = ReadState();
            }
        }

        if (state is not null && backupHash is null)
            throw new InvalidOperationException(string.Format(Resources.CoreStoreBackupMissing, LivePath, BackupPath));
        if (state is not null && backupHash != state.PristineSha256)
            throw new InvalidOperationException("The MOMI state file does not match the verified pristine archive; the backup was preserved.");

        if (liveState == LiveState.Absent)
        {
            if (backupHash is null)
            {
                Logger.Log(Resources.CoreStoreNothingToUninstall);
                return false;
            }
            RestoreBackupTransactionally();
            if (state is null) RemoveState();
            else WritePristineState(backupHash!);
            return true;
        }

        if (liveState == LiveState.Unmarked && state is null)
        {
            // A legacy unmarked archive is treated as vanilla. Keep the
            // live archive and remove only the legacy, untracked backup.
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            return true;
        }

        if (backupHash is null)
            throw new InvalidOperationException(string.Format(Resources.CoreStoreBackupMissing, LivePath, BackupPath));

        if (state is not null && (liveState is LiveState.Unmarked or LiveState.Marked))
        {
            var liveHash = Sha256File(LivePath);
            if (liveHash != state.GeneratedLiveSha256 && liveHash != state.PristineSha256)
                throw UnknownLiveArchive(liveHash, state);
        }

        if (state is null && liveState == LiveState.Marked && backupHash is null)
            throw new InvalidOperationException(string.Format(Resources.CoreStoreBackupMissing, LivePath, BackupPath));

        RestoreBackupTransactionally();
        if (state is null) RemoveState();
        else WritePristineState(backupHash);
        return true;
    }

    /// <summary>
    /// Returns whether the live archive has a MOMI installation that can be
    /// offered to the user for removal. This is deliberately independent of
    /// the enabled state of the currently displayed mod list.
    /// </summary>
    public bool HasMomiInstallation()
    {
        try
        {
            RecoverPendingStateCommit();
            var state = ReadState();
            if (state is not null)
            {
                if (!File.Exists(LivePath) || state.GeneratedLiveSha256 == state.PristineSha256)
                    return false;

                // A stale state file must not enable Uninstall after a game
                // update or manual restoration. The live archive must still
                // carry MOMI's marker before it is considered removable.
                using var markedArchive = ZipFile.OpenRead(LivePath);
                return markedArchive.GetEntry("manifest.toml") is not null;
            }

            if (!File.Exists(LivePath)) return false;
            using var archive = ZipFile.OpenRead(LivePath);
            return archive.GetEntry("manifest.toml") is not null;
        }
        catch
        {
            // A damaged or unknown archive must not enable a destructive
            // action. The installer will report the detailed diagnostic if
            // the user repairs the archive and retries.
            return false;
        }
    }

    /// <summary>
    /// Reads the mod IDs and versions recorded by the last successful MOMI
    /// rebuild. A null result means that no valid MOMI state file exists.
    /// </summary>
    public RecordedInstallState? GetRecordedInstallState()
    {
        RecoverPendingStateCommit();
        var state = ReadState();
        if (state is null) return null;

        return new RecordedInstallState(
            state.Mods,
            state.PristineSha256,
            state.GeneratedLiveSha256,
            state.InstalledAtUtc);
    }

    /// <summary>
    /// Checks whether an unknown live archive can be safely replaced by the
    /// verified AIM backup. This is deliberately read-only: callers must ask
    /// explicitly before anything is quarantined or restored.
    /// </summary>
    public ForeignArchiveRecoveryAssessment AssessForeignArchiveRecovery()
    {
        RecoverPendingStateCommit();

        var state = ReadState();
        if (state is null)
            return new(ForeignArchiveRecoveryStatus.Blocked, null, null,
                "There is no AIM state file to prove which game version the backup belongs to.");

        string? backupHash;
        try
        {
            backupHash = EnsureReadableBackup();
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            return new(ForeignArchiveRecoveryStatus.Blocked, null, null,
                $"The verified backup is missing or unreadable: {exception.Message}");
        }

        if (backupHash is null)
            return new(ForeignArchiveRecoveryStatus.Blocked, null, null,
                "The verified backup is missing.");

        if (!string.Equals(backupHash, state.PristineSha256, StringComparison.OrdinalIgnoreCase))
            return new(ForeignArchiveRecoveryStatus.Blocked, null, backupHash,
                "The backup no longer matches the pristine archive recorded by AIM.");

        if (GameExecutablePath is null || string.IsNullOrWhiteSpace(state.GameExecutableSha256))
            return new(ForeignArchiveRecoveryStatus.Blocked, null, backupHash,
                "The game executable fingerprint is unavailable, so the backup version cannot be verified.");

        if (Sha256File(GameExecutablePath) != state.GameExecutableSha256)
            return new(ForeignArchiveRecoveryStatus.Blocked, null, backupHash,
                "The game executable changed after the backup was recorded; verify the game before recovery.");

        if (!File.Exists(LivePath))
            return new(ForeignArchiveRecoveryStatus.Recoverable, null, backupHash,
                "The live archive is missing; the verified backup can restore it.");

        string liveHash;
        try
        {
            liveHash = Sha256File(LivePath);
        }
        catch (IOException exception)
        {
            return new(ForeignArchiveRecoveryStatus.Blocked, null, backupHash,
                $"The live archive cannot be read: {exception.Message}");
        }

        if (liveHash == state.PristineSha256 || liveHash == state.GeneratedLiveSha256)
            return new(ForeignArchiveRecoveryStatus.NotRequired, liveHash, backupHash,
                "The live archive is already known to AIM.");

        return new(ForeignArchiveRecoveryStatus.Recoverable, liveHash, backupHash,
            "The live archive is foreign to AIM, but the verified backup matches the current game version.");
    }

    /// <summary>
    /// Quarantines an unknown live archive and restores the verified backup.
    /// The operation refuses to run unless the read-only assessment says it is
    /// safe, so foreign MOMI installations are never silently discarded.
    /// </summary>
    public string RecoverForeignArchive()
    {
        var assessment = AssessForeignArchiveRecovery();
        if (assessment.Status != ForeignArchiveRecoveryStatus.Recoverable)
            throw new InvalidOperationException(assessment.Reason);

        string? quarantinePath = null;
        if (File.Exists(LivePath))
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            quarantinePath = Path.Combine(Path.GetDirectoryName(LivePath)!, $"assets.foreign-{stamp}.zip");
            File.Copy(LivePath, quarantinePath, false);
        }

        RestoreBackupTransactionally();
        WritePristineState(assessment.BackupSha256!);
        return quarantinePath ?? string.Empty;
    }

    private void RestoreBackupTransactionally()
    {
        EnsureReadableBackup();
        Abort();
        File.Copy(BackupPath, TemporaryPath, true);
        try
        {
            ValidateArchive(TemporaryPath);
            AtomicReplace(TemporaryPath, LivePath);
        }
        catch (IOException exception)
        {
            CleanupTemporary();
            throw new IOException(string.Format(Resources.CoreStoreRestoreFailed, LivePath), exception);
        }
    }

    private string? EnsureReadableBackup()
    {
        if (!File.Exists(BackupPath)) return null;
        try
        {
            ValidateArchive(BackupPath);
        }
        catch (InvalidDataException)
        {
            // A pre-1.0.9 backup is valid data, but cannot be rebuilt with
            // the flat archive layout. Keep it readable only long enough for
            // EnsureBackup/Uninstall to replace it with Steam's current,
            // unmarked archive after a game update.
            ValidateArchive(BackupPath, "assets/gml/objects/Game.gml");
        }
        return Sha256File(BackupPath);
    }

    private static bool UsesLegacyArchiveLayout(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        return archive.Entries.Any(entry => entry.FullName.Replace('\\', '/')
            .Equals("assets/gml/objects/Game.gml", StringComparison.OrdinalIgnoreCase));
    }

    private LiveState ReadLiveState()
    {
        if (!File.Exists(LivePath)) return LiveState.Absent;
        try
        {
            ValidateArchive(LivePath);
            using var archive = ZipFile.OpenRead(LivePath);
            return archive.GetEntry("manifest.toml") is null ? LiveState.Unmarked : LiveState.Marked;
        }
        catch (InvalidDataException) { return LiveState.Unreadable; }
        catch (IOException) { return LiveState.Unreadable; }
    }

    private StoreState? ReadState()
    {
        if (!File.Exists(StatePath)) return null;
        try
        {
            var root = Toml.ParseToml(File.ReadAllText(StatePath));
            if (!root.TryGetValue("schema_version", out var schema) || schema is not long version || version != 1)
                throw new FormatException("Unsupported state schema version");
            DateTimeOffset? installedAt = null;
            if (root.TryGetValue("installed_at_utc", out var installed) && installed is string installedText &&
                DateTimeOffset.TryParse(installedText, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
                installedAt = parsed;

            var executableHash = root.TryGetValue("game_executable_sha256", out var executable) && executable is string executableText
                ? executableText
                : null;

            var installedMods = new List<InstalledModState>();
            if (root.TryGetValue("mods", out var modsValue) && modsValue is TomlTableArray mods)
            {
                foreach (var item in mods)
                {
                    if (item is not TomlTable table) continue;
                    if (table.TryGetValue("id", out var id) && id is string modId &&
                        table.TryGetValue("version", out var modVersionValue) && modVersionValue is string modVersion)
                        installedMods.Add(new InstalledModState(modId, modVersion));
                }
            }

            return new StoreState(
                GetString(root, "pristine_sha256"),
                GetString(root, "generated_live_sha256"),
                installedAt,
                executableHash,
                installedMods);
        }
        catch (Exception exception) when (exception is FormatException or IOException or TomlException)
        {
            throw new InvalidOperationException($"MOMI state file is invalid: {StatePath}", exception);
        }
    }

    private static string GetString(TomlTable root, string key) =>
        root.TryGetValue(key, out var value) && value is string text && !string.IsNullOrWhiteSpace(text)
            ? text
            : throw new FormatException($"Missing state field '{key}'");

    private string SerializeState(string pristineHash, string generatedHash, IEnumerable<InstalledModState> installedMods)
    {
        var root = new TomlTable
        {
            ["schema_version"] = 1L,
            ["pristine_sha256"] = pristineHash,
            ["generated_live_sha256"] = generatedHash,
            ["momi_version"] = Assembly.GetEntryAssembly()?.GetName().Version?.ToString()
                               ?? GetType().Assembly.GetName().Version?.ToString() ?? "unknown",
            ["installed_at_utc"] = DateTimeOffset.UtcNow.ToString("O"),
        };
        if (GameExecutablePath is not null)
            root["game_executable_sha256"] = Sha256File(GameExecutablePath);
        var mods = new TomlTableArray();
        foreach (var mod in installedMods.OrderBy(m => m.Id, StringComparer.Ordinal))
            mods.Add(new TomlTable { ["id"] = mod.Id, ["version"] = mod.Version });
        root["mods"] = mods;
        return TomlSerializer.Serialize(root);
    }

    private static void ValidateArchive(string path, string expectedGameEntry = "gml/objects/Game.gml")
    {
        using var archive = ZipFile.OpenRead(path);
        // Current Fields of Mistria assets archives contain about 122k entries.
        // Keep a bounded ceiling with room for future game updates.
        const int maxEntries = 250_000;
        const long maxEntryBytes = 256L * 1024 * 1024;
        const long maxTotalBytes = 2L * 1024 * 1024 * 1024;
        if (archive.Entries.Count > maxEntries)
            throw new InvalidDataException("Archive contains too many entries.");
        var normalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hasExpectedGameEntry = false;
        long totalBytes = 0;
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            var key = name.TrimEnd('/');
            if (key.Length == 0 || key.StartsWith('/') || key.Contains("../", StringComparison.Ordinal) ||
                key.Contains(':') || !normalized.Add(key))
                throw new InvalidDataException($"Archive contains a duplicate or invalid normalized path: {entry.FullName}");
            if (entry.Length > maxEntryBytes || (totalBytes += entry.Length) > maxTotalBytes)
                throw new InvalidDataException("Archive exceeds the supported size limits.");
            if (name.Equals(expectedGameEntry, StringComparison.OrdinalIgnoreCase)) hasExpectedGameEntry = true;

            using var input = entry.Open();
            input.CopyTo(Stream.Null); // verifies the entry CRC while reading

            if (name.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
            {
                using var text = entry.Open();
                using var reader = new StreamReader(text, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
                try
                {
                    Toml.ParseToml(reader.ReadToEnd());
                }
                catch (Exception exception) when (exception is TomlException or FormatException)
                {
                    throw new InvalidDataException($"Invalid TOML in archive entry '{name}'.", exception);
                }
            }
        }
        if (!hasExpectedGameEntry) throw new InvalidDataException("Archive contains no expected game entries");
    }

    private static void CopyVerified(string source, string destination)
    {
        ValidateArchive(source);
        var temp = destination + ".tmp";
        SafeDelete(temp);
        try
        {
            File.Copy(source, temp, false);
            AtomicReplace(temp, destination);
            if (Sha256File(source) != Sha256File(destination))
                throw new IOException("Pristine archive hash verification failed");
        }
        finally
        {
            SafeDelete(temp);
        }
    }

    private void WritePristineState(string pristineHash)
    {
        var stateTemp = StatePath + ".tmp";
        SafeDelete(stateTemp);
        var stateText = SerializeState(pristineHash, pristineHash, []);
        Toml.ParseToml(stateText);
        WriteExclusiveReplacement(stateTemp, stateText);
        PublishState(stateTemp, StatePath);
    }

    /// <summary>
    /// Virtual only to let the focused store test simulate a state-file failure after the archive
    /// has been published. Production always uses the same atomic replacement primitive.
    /// </summary>
    protected virtual void PublishState(string source, string destination) => AtomicReplace(source, destination);

    private void WritePendingStateCommit(string generatedHash, string stateText)
    {
        SafeDelete(PendingStatePath);
        var pending = JsonSerializer.Serialize(new PendingStateCommit(generatedHash, stateText));
        WriteExclusiveReplacement(PendingStatePath, pending);
    }

    private void RecoverPendingStateCommit()
    {
        if (!File.Exists(PendingStatePath)) return;

        PendingStateCommit pending;
        try
        {
            pending = JsonSerializer.Deserialize<PendingStateCommit>(File.ReadAllText(PendingStatePath))
                      ?? throw new FormatException("Pending state recovery data was empty.");
            if (string.IsNullOrWhiteSpace(pending.GeneratedLiveSha256) || string.IsNullOrWhiteSpace(pending.StateText))
                throw new FormatException("Pending state recovery data was incomplete.");
            Toml.ParseToml(pending.StateText);
        }
        catch (Exception exception) when (exception is JsonException or FormatException or TomlException or IOException)
        {
            throw new InvalidOperationException(
                string.Format(Resources.CoreStorePendingStateRecoveryInvalid, PendingStatePath),
                exception);
        }

        if (!File.Exists(LivePath) || Sha256File(LivePath) != pending.GeneratedLiveSha256)
        {
            // The process did not get as far as publishing the new archive. The previous state is
            // still authoritative, so this abandoned intent can be removed safely.
            SafeDelete(PendingStatePath);
            return;
        }

        var recoveryTemp = StatePath + ".recovery.tmp";
        SafeDelete(recoveryTemp);
        try
        {
            WriteExclusiveReplacement(recoveryTemp, pending.StateText);
            PublishState(recoveryTemp, StatePath);
            SafeDelete(PendingStatePath);
        }
        catch (IOException exception)
        {
            SafeDelete(recoveryTemp);
            throw new IOException(
                Resources.CoreStoreStateRecoveryFailed,
                exception);
        }
    }

    private static void WriteExclusiveReplacement(string path, string text) =>
        WriteExclusiveReplacement(path, Encoding.UTF8.GetBytes(text));

    private static void WriteExclusiveReplacement(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(true);
    }

    private static void SafeDelete(string path)
    {
        if (!File.Exists(path)) return;
        File.Delete(path);
    }

    private static void AtomicReplace(string source, string destination)
    {
        const int maxAttempts = 15;
        IOException? lastIOException = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                if (File.Exists(destination))
                    File.Replace(source, destination, null, ignoreMetadataErrors: true);
                else
                    File.Move(source, destination);
                return;
            }
            catch (PlatformNotSupportedException)
            {
                File.Move(source, destination, overwrite: true);
                return;
            }
            catch (IOException) when (!File.Exists(destination))
            {
                File.Move(source, destination);
                return;
            }
            catch (IOException exception)
            {
                lastIOException = exception;
                if (attempt == maxAttempts) break;
                Thread.Sleep(TimeSpan.FromSeconds(1));
            }
        }

        throw new IOException(
            $"Could not replace '{destination}' after {maxAttempts} attempts because another process kept the file locked.",
            lastIOException);
    }

    private static void StoreDiagnostic(string message)
    {
        if (DiagnosticsEnabled())
            Logger.Log($"[diagnostic] {message}");
    }

    private static void StoreDiagnosticSnapshot(string label)
    {
        if (!DiagnosticsEnabled()) return;

        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var managed = GC.GetTotalMemory(forceFullCollection: false) / 1024d / 1024d;
        var rss = process.WorkingSet64 / 1024d / 1024d;
        var privateBytes = process.PrivateMemorySize64 / 1024d / 1024d;
        StoreDiagnostic($"Commit metrics [{label}]: managed={managed:0} MB, rss={rss:0} MB, private={privateBytes:0} MB");
    }

    private static bool DiagnosticsEnabled()
    {
        var enabled = Environment.GetEnvironmentVariable("AIM_DIAGNOSTICS");
        return enabled is "1" or "true" or "on";
    }

    private static bool IsTruthy(string? value) =>
        value is not null && (value.Equals("1", StringComparison.OrdinalIgnoreCase)
                              || value.Equals("true", StringComparison.OrdinalIgnoreCase)
                              || value.Equals("on", StringComparison.OrdinalIgnoreCase));

    private void CleanupTemporary()
    {
        _temporaryPath = null;
        if (File.Exists(TemporaryPath))
        {
            try { File.Delete(TemporaryPath); } catch { /* next run reports a stale temp */ }
        }
    }

    private void RemoveState()
    {
        if (File.Exists(StatePath)) File.Delete(StatePath);
    }

    private static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static InvalidOperationException UnknownLiveArchive(string liveHash, StoreState state) =>
        new($"The live assets archive is not the known MOMI output or pristine archive (SHA-256 {liveHash}); possible game update or external modification. The verified backup was preserved. Reinstall/verify the game before retrying.");

    private bool IsGameUpdate(StoreState state)
    {
        if (GameExecutablePath is null) return false;

        if (!string.IsNullOrWhiteSpace(state.GameExecutableSha256))
            return Sha256File(GameExecutablePath) != state.GameExecutableSha256;

        // State files written by older MOMI versions did not store an
        // executable fingerprint. The timestamp is only a migration fallback;
        // future state files use the stronger hash comparison above.
        return state.InstalledAtUtc is not null &&
               File.GetLastWriteTimeUtc(GameExecutablePath) > state.InstalledAtUtc.Value.UtcDateTime;
    }

    private void AdoptVanillaUpdate(string liveHash)
    {
        PreservePreviousBackup();
        CopyVerified(LivePath, BackupPath);
        WritePristineState(liveHash);
    }

    private void PreservePreviousBackup()
    {
        if (!File.Exists(BackupPath)) return;

        var directory = Path.GetDirectoryName(BackupPath)!;
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
        var previous = Path.Combine(directory, $"assets.bak.momi-previous-{stamp}.zip");
        var temp = previous + ".tmp";
        SafeDelete(temp);
        File.Copy(BackupPath, temp, false);
        try
        {
            ValidateArchive(temp);
        }
        catch (InvalidDataException)
        {
            ValidateArchive(temp, "assets/gml/objects/Game.gml");
        }
        AtomicReplace(temp, previous);
    }

    private sealed record StoreState(
        string PristineSha256,
        string GeneratedLiveSha256,
        DateTimeOffset? InstalledAtUtc,
        string? GameExecutableSha256,
        IReadOnlyList<InstalledModState> Mods);

    private sealed record PendingStateCommit(string GeneratedLiveSha256, string StateText);
}
