using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CosmicMiner.Launcher;

/// <summary>
/// Thin desktop shell for the game. All game logic lives in the "game" folder
/// next to this exe (plain HTML/JS), so Game-update.exe can replace it without
/// touching this file.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private const string Host = "cosmicminer.local";
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(5, 8, 19) };
    private bool _saved;

    public MainForm()
    {
        Text = "Cosmic Miner";
        BackColor = Color.FromArgb(5, 8, 19);
        ClientSize = new Size(1100, 700);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? Icon;
        Controls.Add(_web);
        Load += async (_, _) => await InitAsync();
        FormClosing += OnClosing;
    }

    private async Task InitAsync()
    {
        var installDir = Path.GetDirectoryName(Environment.ProcessPath)!;
        var gameDir = Path.Combine(installDir, "game");
        var indexFile = Path.Combine(gameDir, "index.html");

        if (!File.Exists(indexFile))
        {
            MessageBox.Show($"Game files not found:\n{gameDir}\n\nRun Game-update.exe to download them.",
                "Cosmic Miner", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
            return;
        }

        try
        {
            // Keep browser data (the game's save!) outside the install folder so updates never touch it.
            var userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CosmicMiner", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await _web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "The Microsoft WebView2 Runtime is required but could not be started.\n" +
                "Install it from https://developer.microsoft.com/microsoft-edge/webview2/\n\n" + ex.Message,
                "Cosmic Miner", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        var core = _web.CoreWebView2;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.NewWindowRequested += (_, e) => e.Handled = true;

        // A fixed https origin means the save in localStorage survives every update.
        core.SetVirtualHostNameToFolderMapping(Host, gameDir, CoreWebView2HostResourceAccessKind.Allow);
        var stamp = File.GetLastWriteTimeUtc(indexFile).Ticks; // cache-bust after updates
        core.Navigate($"https://{Host}/index.html?v={stamp}");
    }

    // Ask the game to save before the window disappears.
    private async void OnClosing(object? sender, FormClosingEventArgs e)
    {
        if (_saved || _web.CoreWebView2 is null) return;
        e.Cancel = true;
        _saved = true;
        try
        {
            await _web.CoreWebView2.ExecuteScriptAsync("if (typeof inGame !== 'undefined' && inGame) save();")
                .WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch { /* closing anyway */ }
        Close();
    }
}
