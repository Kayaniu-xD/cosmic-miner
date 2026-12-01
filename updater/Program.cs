using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;

// Game-update.exe: downloads the newest version of the game from GitHub and
// replaces the "game" folder next to this exe. Your save is stored elsewhere
// (%LOCALAPPDATA%\CosmicMiner) and is never touched.

const string Owner = "Kayaniu-xD";
const string Repo = "cosmic-miner";
const string Branch = "main";
const string GameFolderInRepo = "game";

var installDir = Path.GetDirectoryName(Environment.ProcessPath)!;
var gameDir = Path.Combine(installDir, "game");
var versionFile = Path.Combine(installDir, "version.txt");

using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Game-update", "1.0"));

int exitCode = 0;
try
{
    Console.WriteLine("=== Cosmic Miner updater ===");
    Console.WriteLine($"Install folder: {installDir}\n");

    // 1. Is the game running? Ask the user to close it.
    while (Process.GetProcessesByName("Game").Length > 0)
    {
        Console.WriteLine("The game is running. Close it, then press Enter to continue...");
        Console.ReadLine();
    }

    // 2. What's the newest version on GitHub?
    Console.WriteLine("Checking for updates...");
    string? latest = null;
    try
    {
        // git's own "list refs" endpoint: never cached (the REST API caches answers for 60s,
        // which would hide a change you pushed a moment ago) and has no rate limit.
        var refs = await http.GetStringAsync(
            $"https://github.com/{Owner}/{Repo}.git/info/refs?service=git-upload-pack");
        var m = System.Text.RegularExpressions.Regex.Match(refs, $@"([0-9a-f]{{40}}) refs/heads/{Branch}\b");
        if (!m.Success) throw new InvalidOperationException($"branch '{Branch}' not found");
        latest = m.Groups[1].Value;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"(Could not read the latest version number: {ex.Message}. Downloading anyway.)");
    }

    var installed = File.Exists(versionFile) ? File.ReadAllText(versionFile).Trim() : null;
    if (latest is not null && latest == installed && File.Exists(Path.Combine(gameDir, "index.html")))
    {
        Console.WriteLine($"\nAlready up to date (version {latest[..7]}). Nothing to do.");
        return 0;
    }
    Console.WriteLine(installed is null
        ? $"Installing version {latest?[..7] ?? "latest"}..."
        : $"Updating {installed[..7]} -> {latest?[..7] ?? "latest"}...");

    // 3. Download the repo as a zip.
    var tmp = Path.Combine(Path.GetTempPath(), "CosmicMinerUpdate-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tmp);
    try
    {
        var zipPath = Path.Combine(tmp, "repo.zip");
        Console.WriteLine("Downloading...");
        using (var resp = await http.GetAsync($"https://github.com/{Owner}/{Repo}/archive/{latest ?? "refs/heads/" + Branch}.zip",
                   HttpCompletionOption.ResponseHeadersRead))
        {
            resp.EnsureSuccessStatusCode();
            await using var fs = File.Create(zipPath);
            await resp.Content.CopyToAsync(fs);
        }

        // 4. Extract and locate the game folder.
        Console.WriteLine("Extracting...");
        var extractDir = Path.Combine(tmp, "x");
        ZipFile.ExtractToDirectory(zipPath, extractDir);
        var repoRoot = Directory.GetDirectories(extractDir).Single();
        var newGame = Path.Combine(repoRoot, GameFolderInRepo);
        if (!File.Exists(Path.Combine(newGame, "index.html")))
            throw new InvalidOperationException($"The repo has no '{GameFolderInRepo}/index.html'.");

        // 5. Swap folders (with rollback if anything fails).
        Console.WriteLine("Installing...");
        var staging = gameDir + ".new";
        var backup = gameDir + ".old";
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        if (Directory.Exists(backup)) Directory.Delete(backup, true);
        CopyDirectory(newGame, staging);

        var hadOld = Directory.Exists(gameDir);
        try
        {
            if (hadOld) Directory.Move(gameDir, backup);
            Directory.Move(staging, gameDir);
        }
        catch
        {
            if (!Directory.Exists(gameDir) && Directory.Exists(backup)) Directory.Move(backup, gameDir);
            throw;
        }
        if (Directory.Exists(backup)) Directory.Delete(backup, true);

        if (latest is not null) File.WriteAllText(versionFile, latest);
        Console.WriteLine("\nDone! The game is up to date. Start it with Game.exe.");
    }
    finally
    {
        try { Directory.Delete(tmp, true); } catch { /* temp cleanup is best-effort */ }
    }
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"\nCould not reach GitHub: {ex.Message}\nCheck your internet connection and try again.");
    exitCode = 1;
}
catch (Exception ex)
{
    Console.WriteLine($"\nUpdate failed: {ex.Message}\nYour existing game was left as it was.");
    exitCode = 1;
}
finally
{
    Console.WriteLine("\nPress Enter to close.");
    Console.ReadLine();
}
return exitCode;

static void CopyDirectory(string from, string to)
{
    Directory.CreateDirectory(to);
    foreach (var f in Directory.GetFiles(from))
        File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
    foreach (var d in Directory.GetDirectories(from))
        CopyDirectory(d, Path.Combine(to, Path.GetFileName(d)));
}
