# Cosmic Miner

An idle game with a start menu, packaged as a Windows desktop app.

## Folders

| Folder | What it is |
|---|---|
| `game/` | The game itself (HTML/CSS/JS). **This is what gets updated.** |
| `launcher/` | Source for `Game.exe`, a small window (WebView2) that runs `game/`. |
| `updater/` | Source for `Game-update.exe`, which downloads the newest `game/` from this repo. |
| `build.ps1` | Builds everything into `dist/CosmicMiner/`. |

## Build (needs the .NET SDK)

```powershell
.\build.ps1
```

Result: `dist\CosmicMiner\` containing `Game.exe`, `Game-update.exe` and `game\`.
Copy that folder anywhere you like.

## Update workflow

1. Edit files in `game/`, then `git commit` and `git push` to `main`.
2. On any PC with the game installed, run **`Game-update.exe`**. It downloads the latest `main`
   and replaces the `game/` folder next to it. Your save is kept (it lives in `%LOCALAPPDATA%\CosmicMiner`).

Changes to `launcher/` or `updater/` (the exes themselves) are not delivered by the updater;
rebuild with `build.ps1` for those.
