# Wave 0.5.0 · Third-party components

The Windows package includes the following unmodified runtime and command-line tools. Each component retains its upstream license. Wave starts the media tools as separate processes.

| Component | Version and source | Notices |
| --- | --- | --- |
| .NET and Windows Desktop | [Microsoft .NET 10.0.12](https://github.com/dotnet/runtime/tree/v10.0.12) and [WPF](https://github.com/dotnet/wpf/tree/v10.0.12) | MIT and third-party notices in notices/ |
| yt-dlp.exe | [2026.12.12 release](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.12.12) · [Source archive](https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.tar.gz) | [Binary licensing and bundled dependencies](https://github.com/yt-dlp/yt-dlp/blob/2026.12.12/README.md#licensing) · GPLv3+ for the bundled executable |
| ffmpeg.exe and ffprobe.exe | [FFmpeg 065ec55e1d](https://github.com/FFmpeg/FFmpeg/tree/065ec55e1dd4f6edf5b85a1e5dc7b90e2315849a) · [Windows LGPL build](https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/tag/autobuild-2026-12-21-12-44) · [Build scripts](https://github.com/FFmpeg-Builds/FFmpeg-Builds) | LGPLv3, see media/LICENSE.txt and notices/GPLv3.txt |

Run `media\ffmpeg.exe -buildconf` for the build configuration. The browser extensions are included as unpacked source. The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php).
