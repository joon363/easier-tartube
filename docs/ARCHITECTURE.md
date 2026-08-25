# Easier Tartube - Architecture and Technical Design

## 1. Overview & Philosophy
**Easier Tartube** is a streamlined, lightweight desktop application designed for Windows users who want a direct, native, and reliable YouTube downloader without:
- Heavy Electron/web browser runtimes or web-based overhead.
- AI slop UI, unnecessary animations, or convoluted setup steps.
- Complex python/pip environment installation issues.

It adopts the proven core format mappings and media processing strategies from **Tartube** and **yt-dlp**, providing an intuitive interface that delivers instant utility.

---

## 2. Technical Architecture

```
+-------------------------------------------------------------------------+
|                              Easier Tartube UI                          |
|  +---------------------------------+  +-------------------------------+ |
|  |           Main Page             |  |      History & Logs Tab       | |
|  | - Dynamic URL Rows (1..N)       |  | - Table of Download Tasks     | |
|  | - Format Selectors (Best/Audio) |  | - Open File in Explorer       | |
|  | - Folder Browse Picker          |  | - Detailed Error Logs & Copy  | |
|  | - Start / Cancel Controls       |  |                               | |
|  +---------------------------------+  +-------------------------------+ |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|                           DownloaderEngine                              |
|  - Process supervisor for yt-dlp.exe                                    |
|  - Real-time stdout/stderr stream parsing (percentage, ETA, speed)     |
|  - Format argument translation                                          |
+-------------------------------------------------------------------------+
                                    |
        +---------------------------+---------------------------+
        v                                                       v
+-------------------------------+               +-------------------------------+
|       DependencyHelper        |               |        HistoryManager         |
| - Standalone binary locator   |               | - CSV/JSON local persistence  |
| - Auto-fetch for yt-dlp       |               | - Error message recording     |
+-------------------------------+               +-------------------------------+
```

---

## 3. Format Presets & Premiere Pro Compatibility (H.264 / AAC)

By default, YouTube serves high-resolution streams in **VP9 / AV01 / Opus** inside `.webm` or `.mkv` wrappers, which Adobe Premiere Pro, DaVinci Resolve, and standard video editors cannot import without errors.

Easier Tartube solves this by:
1. Prioritizing native **H.264 (`avc1`) video + AAC (`mp4a`) audio** streams directly.
2. If YouTube only provides VP9/AV01 for that resolution, automatically recoding to standard **H.264 MP4 (`--recode-video mp4`)** so it imports directly into Premiere Pro with zero codec issues.

| Format Selector Option | Arguments Passed to `yt-dlp` |
|---|---|
| **Best Quality (Default / H.264 MP4)** | `-f "bv*[vcodec^=avc1]+ba*[acodec^=mp4a]/bv*+ba/b" --recode-video mp4` |
| **1080p (MP4 - Premiere/H.264)** | `-f "bv*[vcodec^=avc1][height<=1080]+ba*[acodec^=mp4a]/bv*[height<=1080]+ba/b[height<=1080]/best" --recode-video mp4` |
| **720p (MP4 - Premiere/H.264)** | `-f "bv*[vcodec^=avc1][height<=720]+ba*[acodec^=mp4a]/bv*[height<=720]+ba/b[height<=720]/best" --recode-video mp4` |
| **480p (MP4 - Premiere/H.264)** | `-f "bv*[vcodec^=avc1][height<=480]+ba*[acodec^=mp4a]/bv*[height<=480]+ba/b[height<=480]/best" --recode-video mp4` |
| **Audio Only (MP3)** | `-x --audio-format mp3 --audio-quality 0` |
| **Audio Only (M4A/AAC)** | `-x --audio-format m4a` |
| **Audio Only (Best/WAV)** | `-x --audio-format wav` |

---

## 4. Key Subsystems

### 4.1 Dependency Management (`DependencyHelper.cs`)
- Searches for `yt-dlp.exe` and `ffmpeg.exe` in:
  1. Application `bin/` subfolder (`./bin/yt-dlp.exe`)
  2. Application root directory (`./yt-dlp.exe`)
  3. System `PATH` environment variable.
- If missing, provides an integrated one-click async downloader directly fetching the official signed standalone `yt-dlp.exe` from GitHub releases into `./bin/`.

### 4.2 UI & Dynamic Controls (`MainForm.cs`, `UrlRowControl.cs`)
- Pure native Windows Forms controls compiled with Windows built-in `csc.exe`.
- Zero 3rd-party dependencies.
- `+ Add URL` dynamically spawns new `UrlRowControl` rows.
- `- Remove Last` cleans up the bottom row.
- Multi-line clipboard paste auto-populates URLs from batches.

### 4.3 History & Error Tracking (`HistoryManager.cs`)
- Automatically records every download attempt with timestamp, format, title, destination filepath, and status.
- Failed attempts store exact stderr error output for one-click review and troubleshooting.
