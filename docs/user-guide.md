# ClipForge User Guide

ClipForge is a premium bulk downloader for YouTube, TikTok, and Instagram.
This guide covers installation, usage, presets, cookies, and troubleshooting.

## Screenshot

![ClipForge UI](screenshots/clipforge-ui.png)

## Getting Started

1) Build or download the ClipForge EXE.
2) Launch ClipForge.
3) On first run, ClipForge downloads tools (yt-dlp, ffmpeg, aria2c) to:
   `%LOCALAPPDATA%\ClipForge\Tools`

## Interface Overview

- Header bar shows the app name, version, and queue count.
- Preset row lets you select Best, MP3, Turbo, or Bulk.
- URL input accepts single or multiple links.
- Actions panel:
  - Add to Queue: adds URLs to the queue.
  - Import TXT/CSV: load URLs from a file.
  - Open Folder: opens the download folder.
  - Select Cookies: choose a cookies file.
  - Clear Cookies: remove the selected cookies file.
  - Browser Cookies: choose which browser cookies to use.
  - Fast Mode: enables higher concurrency.
- Queue table shows Platform, Status, Progress, Speed, and Title.

## Presets

- Best: best video up to 720p, safe defaults.
- MP3: audio-only extraction (requires ffmpeg).
- Turbo: faster concurrency settings.
- Bulk: playlist/profile-friendly; allows playlists.

## Adding Links

### Paste

- Paste multiple URLs at once (one per line).
- Only lines starting with http/https are imported.
- Duplicate links are ignored.

### Import TXT/CSV

- TXT: one URL per line.
- CSV: URLs in any column; ClipForge scans each line for http/https links.

## Cookies (Browser or File)

Some content requires cookies (age-restricted, private, region-locked).

- Browser Cookies:
  - Auto uses the default browser.
  - You can select Chrome, Edge, Firefox, Brave, Opera, Vivaldi, or Chromium.
  - If the browser is running, cookie files can be locked; close the browser or use a cookies file.
- Select Cookies:
  - Choose a cookies.txt file in Netscape format.
  - The selected file is used for all downloads until cleared.
- Clear Cookies:
  - Removes the selected cookies file.

## Fast Mode

Fast Mode increases concurrency and enables aria2c when available.
It can speed up large downloads, but final speed depends on the site and your network.

## Download Location

Files are saved to:

`C:\Users\<You>\Videos\ClipForge\<Platform>`

Platforms are grouped into:
- YouTube
- TikTok
- Instagram

File names are sanitized for Windows and trimmed to safe lengths.

## System Tray and Notifications

- ClipForge can minimize to tray.
- Completion or failure uses native Windows notifications.

## Logs and Settings

- Log file: `%LOCALAPPDATA%\ClipForge\clipforge.log`
- Settings: `%LOCALAPPDATA%\ClipForge\settings.json`

Use the log file when diagnosing download errors.

## Troubleshooting

- Download failed:
  - Check your internet connection.
  - Close the browser and retry with Browser Cookies.
  - Or use Select Cookies with a cookies.txt file.
  - Try a different preset (Best or Turbo).
- MP3 fails:
  - Ensure ffmpeg downloaded successfully (first run).
- Slow downloads:
  - Enable Fast Mode and use Turbo preset.
  - Some sites throttle speed; try later or use cookies.

## Uninstall

Delete the app folder and remove:
`%LOCALAPPDATA%\ClipForge`


