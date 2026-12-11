using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace BorInstaller;

/// <summary>
///     Installs a release in a game folder: BepInEx when its version is not the one of the release (its zip extracted
///     over the game folder: the plugins and the config are kept), then the plugins of the release in BepInEx/plugins.
/// </summary>
internal sealed class ModInstaller(string gamePath, IProgress<InstallStep> progress)
{
    /// <summary>
    ///     Gets the BepInEx version installed in a game folder, or null.
    /// </summary>
    /// <param name="gamePath">The game folder.</param>
    /// <returns>The product version of BepInEx.Core.dll.</returns>
    public static string? GetBepInExVersion(string gamePath)
    {
        var core = Path.Combine(gamePath, "BepInEx", "core", "BepInEx.Core.dll");
        return File.Exists(core) ? FileVersionInfo.GetVersionInfo(core).ProductVersion : null;
    }

    /// <summary>
    ///     Installs the release.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <param name="info">The information of the release (release.json).</param>
    /// <param name="cancellation">Stops the install: during a download, or before extracting a zip (never in the
    /// middle of one, which would leave half of BepInEx).</param>
    /// <returns>The task.</returns>
    public async Task InstallAsync(GithubRelease release, ReleaseInfo info, CancellationToken cancellation)
    {
        // BepInEx of the same bits as the game (the Steam game can be 32 bits): installed again when its version or its
        // bits are not the right ones.
        // Never guessed: a 64 bits BepInEx does not start in a 32 bits game.
        var game64 = PeArchitecture.Is64Bit(Path.Combine(gamePath, "Among Us.exe"))
                     ?? throw new InvalidOperationException(Texts.UnknownBits);
        var loader64 = PeArchitecture.Is64Bit(Path.Combine(gamePath, "winhttp.dll"));
        var bepinexInstalled = GetBepInExVersion(gamePath) != info.BepInExVersion || loader64 != game64;
        if (bepinexInstalled)
        {
            var url = game64 ? info.BepInExUrl : info.BepInExUrlX86;
            if (string.IsNullOrEmpty(url))
                throw new InvalidOperationException($"{ReleaseSource.InfoAsset} of {release.Tag} has no BepInEx for a {(game64 ? 64 : 32)} bits game.");

            var bepinex = await DownloadAsync(url, Texts.DownloadingBepInEx, 0, 60, cancellation).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            progress.Report(new InstallStep(Texts.InstallingBepInEx, 60));
            Extract(bepinex, gamePath);
            File.Delete(bepinex);
        }

        var plugins = await DownloadAsync(release.GetAsset(ReleaseSource.PluginsAsset).DownloadUrl, Texts.DownloadingPlugins, 60, 95, cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        progress.Report(new InstallStep(Texts.InstallingPlugins, 95));
        var pluginsFolder = Path.Combine(gamePath, "BepInEx", "plugins");
        Directory.CreateDirectory(pluginsFolder);
        Extract(plugins, pluginsFolder);
        File.Delete(plugins);
        DisableConsole(bepinexInstalled);

        progress.Report(new InstallStep(string.Format(Texts.Culture, Texts.Done, release.Tag), 100));
    }

    // The console of BepInEx turned off on a first install only (no config yet, or BepInEx just installed): a player
    // who turns it on again keeps it after the updates. A new config holds this line only: BepInEx writes the others at
    // its first launch and keeps this value.
    private void DisableConsole(bool bepinexInstalled)
    {
        var config = Path.Combine(gamePath, "BepInEx", "config", "BepInEx.cfg");
        if (!bepinexInstalled && File.Exists(config)) return;

        List<string> lines = File.Exists(config) ? File.ReadAllLines(config).ToList() : [];
        var start = lines.FindIndex(x => x.Trim() == ConsoleSection);
        if (start < 0)
        {
            if (lines.Count > 0) lines.Add(string.Empty);
            lines.AddRange([ConsoleSection, string.Empty, ConsoleDisabled]);
        }
        else
        {
            // The key of the section, before the next section; added at its end when missing.
            var end = lines.FindIndex(start + 1, x => x.TrimStart().StartsWith("[", StringComparison.Ordinal));
            if (end < 0) end = lines.Count;
            var key = lines.FindIndex(start + 1, end - start - 1, x => x.Trim().StartsWith("Enabled", StringComparison.Ordinal) && x.Contains("="));
            if (key < 0)
                lines.Insert(end, ConsoleDisabled);
            else
                lines[key] = ConsoleDisabled;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(config)!);
        File.WriteAllLines(config, lines);
    }

    private const string ConsoleSection = "[Logging.Console]";
    private const string ConsoleDisabled = "Enabled = false";

    // Each file of the zip written over the one there (folders made as needed).
    private static void Extract(string zipPath, string target)
    {
        var root = Path.GetFullPath(target);
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var entry in zip.Entries)
        {
            var path = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{entry.FullName} is out of the target folder.");

            if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
            {
                Directory.CreateDirectory(path);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            entry.ExtractToFile(path, true);
        }
    }

    // Downloads to a temporary file, the progress going from one percent to the other. Cancelled: the download stops
    // and the file is removed.
    private async Task<string> DownloadAsync(string url, string text, int from, int to, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var file = Path.Combine(Path.GetTempPath(), "BOR-MiraAPI-" + Path.GetRandomFileName());
        using var client = ReleaseSource.CreateClient();
        client.DownloadProgressChanged += (_, e) => progress.Report(new InstallStep(text, from + ((to - from) * e.ProgressPercentage / 100)));
        progress.Report(new InstallStep(text, from));
        using var registration = cancellation.Register(client.CancelAsync);
        try
        {
            await client.DownloadFileTaskAsync(new Uri(url), file).ConfigureAwait(false);
        }
        catch (WebException) when (cancellation.IsCancellationRequested)
        {
            File.Delete(file);
            throw new OperationCanceledException(cancellation);
        }

        return file;
    }
}

/// <summary>
///     A step of the installation: its text and the progress, in percent.
/// </summary>
/// <param name="text">The text.</param>
/// <param name="percent">The progress.</param>
internal sealed class InstallStep(string text, int percent)
{
    /// <summary>
    ///     Gets the text.
    /// </summary>
    public string Text { get; } = text;

    /// <summary>
    ///     Gets the progress, in percent.
    /// </summary>
    public int Percent { get; } = percent;
}
