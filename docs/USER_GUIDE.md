# Easier Tartube - User & Contributor Guide

## 1. Quick Start

### Running Easier Tartube
1. Simply double-click `EasierTartube.exe` in the `easier-tartube` folder.
2. If `yt-dlp` is not already installed on your PC, a yellow banner will appear at the top: click **"Download yt-dlp Now"** to automatically install the standalone binary into `bin/yt-dlp.exe`.

### Downloading Videos
1. Paste a video URL into the URL input box.
2. Select your desired format (e.g. `Best Quality (Default)`, `1080p`, `Audio Only (MP3)`).
3. Use the `+ Add URL` button to add more URLs for batch downloading, or click `Paste Multi-line` to paste a whole list of links from your clipboard.
4. Choose your destination folder.
5. Click **"Start Download"**.

---

## 2. Building from Source

No installation of Python, pip, Node.js, or heavyweight IDEs is required. Everything compiles using the built-in Microsoft .NET Framework C# compiler that comes pre-installed with Windows.

To build:
1. Open Command Prompt or PowerShell in the `easier-tartube` directory.
2. Run:
   ```cmd
   build.bat
   ```
3. `EasierTartube.exe` will be generated immediately in the root folder.

---

## 3. Project Directory Layout

```
easier-tartube/
├── bin/                       # Local binaries (e.g., yt-dlp.exe, ffmpeg.exe)
├── docs/                      # Documentation
│   ├── plan.md                # Original design specification
│   ├── ARCHITECTURE.md        # Technical architecture and format definitions
│   └── USER_GUIDE.md          # User manual and building guide
├── src/                       # C# Source Code
│   ├── Program.cs             # Application Entry Point
│   ├── MainForm.cs            # Native UI (Main Page, History Tab, Logs Tab)
│   ├── UrlRowControl.cs       # Dynamic URL box + Format selector row
│   ├── DownloaderEngine.cs    # Process execution and progress parser
│   ├── DependencyHelper.cs    # yt-dlp/ffmpeg locator & downloader
│   └── HistoryManager.cs      # CSV history and error log store
├── build.bat                  # 1-Click zero-dependency build script
└── EasierTartube.exe          # Compiled standalone Windows executable
```

---

## 4. Contributing & Extending

- **Adding Format Presets**: Add new format options to `UrlRowControl.cs` and map their corresponding arguments in `DownloaderEngine.cs`.
- **Handling Extra CLI Flags**: Add custom yt-dlp flags inside `DownloaderEngine.ExecuteJobAsync()`.
