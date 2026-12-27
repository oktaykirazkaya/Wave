# Build Wave on Windows x64

Install the .NET 10 SDK and Node.js. Run these commands from the repository root.

```powershell
dotnet run --project src
dotnet run --project tests
node tests/video.cjs
node tests/capture.cjs
node build-firefox.cjs
```

The desktop project uses the original internal name Akis. To exercise media downloads, put the [matching tools](../THIRD-PARTY.md) in `out/media` as `yt-dlp.exe`, `ffmpeg.exe`, `ffprobe.exe` and the FFmpeg build’s `LICENSE.txt`. Use the win64 LGPL zip and the Windows x64 yt-dlp executable. The hashes in [package.ps1](../package.ps1) pin the shipped binaries.

```powershell
dotnet build tests -o out/tests
Copy-Item out/media out/tests -Recurse -Force
node tests/streams.cjs
node tests/resume.cjs
```

## Packaging

Use a clean checkout with Inno Setup 6 installed under the current user. Align the project version, installer version and output directory in `src/Akis.csproj` and `setup.iss`.

```powershell
dotnet restore src -r win-x64
dotnet restore bridge -r win-x64
.\package.ps1
$env:WAVE_TEST_VERSION = '0.6.8'
dotnet run --project tests
```

The offline installer uses solid LZMA2 compression with a 192 MiB dictionary so that repeated data in the two large media executables can be compressed together. Allow several GB of free memory for the separate compression process on the build machine.

## Release verification

Download the installer and its matching .sig into `out/`. Run `dotnet run --project tools/ReleaseTool -- verify 0.6.8` to verify the RSA-PSS signature and numeric file version.

Only the publisher’s Windows account holds the matching CNG signing key. The release maintainer runs `dotnet run --project tools/ReleaseTool -- sign 0.6.8` and publishes the installer, detached signature and SHA256SUMS.txt together under a stable tag such as `v0.6.8`. Run `dotnet run --project tools/ReleaseTool -- live 0.6.8` to download and verify the published installer against the local build without executing it. Substitute the new version for each subsequent release.

Forks should change the repository and public key in `src/Release.cs` before distributing their own builds.

## Website download contract

Keep the versioned installer and its detached signature for Wave's updater. Before publishing each stable release, upload a byte-identical copy of the installer named `Wave-Setup.exe` alongside them. Verify that both EXE assets have the same SHA-256 digest. The website uses [the direct installer URL](https://github.com/oktaykirazkaya/Wave/releases/latest/download/Wave-Setup.exe) even before the GitHub API responds. Reserve the release page link for release notes.

The Maintain direct Windows download workflow adds the alias automatically if it is missing after publication. Run it manually if a release was created with GITHUB_TOKEN or a workflow needs a retry. Verify the direct URL returns an installer after publishing.
