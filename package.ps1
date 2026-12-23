$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$version=([xml](Get-Content src/Akis.csproj -Raw)).Project.PropertyGroup.Version
$dest="out/Wave-$version"
if(!(Select-String -Path setup.iss -SimpleMatch "AppVersion=$version")){throw 'Check setup.iss version'}
function Assert-WaveHash($file,$sha){
    if((Get-FileHash -LiteralPath $file).Hash -ne $sha){throw "Unexpected binary $file"}
}
Assert-WaveHash out/media/yt-dlp.exe 4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6
Assert-WaveHash out/media/ffmpeg.exe 0E767AD9A7D30C0035C8DCF0E92F341B812ADBEECC2BF3AE5B43787BF3F37599
Assert-WaveHash out/media/ffprobe.exe 30B25D8BBD764A5D5FCC78D2DDCEAD3DBBB18C58D63905DC45E8F4B2BE069A1E
foreach($project in 'src','bridge'){
    dotnet publish $project -r win-x64 --self-contained true -c Release --no-restore -o $dest
    if($LASTEXITCODE){throw "Build failed for $project"}
}
node build-firefox.cjs
if($LASTEXITCODE){throw 'Firefox build failed'}
Copy-Item -Path extension,out/firefox,out/media,notices,LICENSE,THIRD-PARTY.md -Destination $dest -Recurse -Force
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" /Q setup.iss
if($LASTEXITCODE){throw 'Installer build failed'}
