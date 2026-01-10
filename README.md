# ClipForge

ClipForge is a premium, production-grade bulk downloader for YouTube, TikTok, and Instagram.
Built with WPF on .NET 8, it focuses on speed, stability, and a polished desktop experience.

## Screenshot

![ClipForge UI](docs/screenshots/clipforge-ui.png)

## Features

- Bulk paste and TXT/CSV import
- Presets: Best, MP3, Turbo, Bulk
- Fast Mode (higher concurrency)
- Live progress and speed
- Auto platform detection
- Auto folder structure under `Videos\ClipForge`
- Tray mode with notifications
- Browser cookies or cookies file support
- Automatic tool bootstrap (yt-dlp, ffmpeg, aria2c)
- Error logging (no hard crashes)

## Requirements

- Windows 10/11 x64
- .NET 8 SDK for building
- Internet access on first run (tools are downloaded to `%LOCALAPPDATA%\ClipForge\Tools`)

## Usage

1) Paste URLs or import a TXT/CSV file.
2) Choose a preset (Best/MP3/Turbo/Bulk).
3) Click **Add to Queue**.

Downloads are saved to:
`C:\Users\<You>\Videos\ClipForge\<Platform>`

For a full walkthrough, see `docs/user-guide.md`.

## Cookies

- **Browser Cookies: Auto** uses the default browser.
- If the browser is running and the cookie DB is locked, close it or use **Select Cookies** with an exported cookies file.

## Build & Publish

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

Output:
`ClipForge\ClipForge\bin\Release\net8.0-windows\win-x64\publish\ClipForge.exe`

## Project Structure

```
ClipForge/
  ClipForge.sln
  ClipForge/
    Core/
    Services/
    ViewModels/
    Assets/
    Tools/
```

## Credits

- yt-dlp
- ffmpeg
- aria2c

## License

MIT. See `LICENSE`.

Developed by Lahiru Sanjika.

