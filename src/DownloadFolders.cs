using System.IO;
using System.Net.Http;

namespace Akis;

// Numeric values match the Retro category filters. Only these fixed names become subdirectories.
public enum FileGroup { Compressed=1, Documents, Music, Programs, Video, Pictures, Other }

public static class DownloadFolders
{
    public static FileGroup Classify(string name)=>Path.GetExtension(name).ToLowerInvariant() switch {
        ".zip" or ".zipx" or ".7z" or ".rar" or ".gz" or ".tar" or ".tgz" or ".xz" or ".bz2" or ".zst" or ".cab" or ".iso"=>FileGroup.Compressed,
        ".pdf" or ".doc" or ".docx" or ".docm" or ".xls" or ".xlsx" or ".xlsm" or ".csv" or ".ppt" or ".pptx" or ".ppsx" or ".txt" or ".rtf" or ".odt" or ".ods" or ".odp" or ".epub" or ".mobi" or ".md"=>FileGroup.Documents,
        ".mp3" or ".wav" or ".flac" or ".ogg" or ".opus" or ".aac" or ".m4a" or ".wma" or ".aiff" or ".oga"=>FileGroup.Music,
        ".exe" or ".msi" or ".msix" or ".msixbundle" or ".appx" or ".apk" or ".dmg" or ".pkg" or ".deb" or ".rpm" or ".appimage"=>FileGroup.Programs,
        ".mp4" or ".mkv" or ".mov" or ".avi" or ".webm" or ".m4v" or ".ogv" or ".flv" or ".wmv" or ".mpeg" or ".mpg" or ".3gp" or ".m2ts"=>FileGroup.Video,
        ".png" or ".jpeg" or ".jpg" or ".webp" or ".avif" or ".gif" or ".bmp" or ".ico" or ".svg" or ".heic" or ".tiff" or ".tif" or ".psd"=>FileGroup.Pictures,
        _=>FileGroup.Other
    };

    public static string Suggest(string url){
        if(Media.YouTubeId(url) is string id)return "YouTube - "+id+".mkv";
        var name=Job.Safe(Uri.UnescapeDataString(Path.GetFileName(new Uri(url).AbsolutePath)));
        if(Media.IsStream(url))return Path.ChangeExtension(name,".mkv");
        return IsEndpoint(name)?Path.GetFileNameWithoutExtension(name):name;
    }
    static bool IsEndpoint(string name)=>Path.GetExtension(name).ToLowerInvariant() is ".php" or ".aspx" or ".asp" or ".jsp" or ".ashx" or ".do" or ".download";

    static string Extension(string? type)=>type switch {
        "application/pdf"=>".pdf", "text/plain"=>".txt", "text/csv"=>".csv",
        "application/msword"=>".doc", "application/vnd.ms-excel"=>".xls",
        "application/vnd.ms-powerpoint"=>".ppt", "application/epub+zip"=>".epub",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"=>".docx",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"=>".xlsx",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation"=>".pptx",
        "application/zip" or "application/x-zip-compressed"=>".zip",
        "application/x-7z-compressed"=>".7z", "application/vnd.rar" or "application/x-rar-compressed"=>".rar",
        "application/gzip"=>".gz", "application/x-tar"=>".tar",
        "audio/mpeg"=>".mp3", "audio/mp4"=>".m4a", "audio/flac"=>".flac",
        "audio/ogg"=>".ogg", "audio/aac"=>".aac", "audio/wav" or "audio/x-wav"=>".wav",
        "video/mp4"=>".mp4", "video/webm"=>".webm", "video/ogg"=>".ogv",
        "video/quicktime"=>".mov", "video/x-matroska"=>".mkv", "video/x-msvideo"=>".avi",
        "image/jpeg"=>".jpg", "image/png"=>".png", "image/gif"=>".gif",
        "image/webp"=>".webp", "image/avif"=>".avif", "image/bmp"=>".bmp",
        _=>""
    };

    public static string Destination(string root,FileGroup group){
        string folder=group.ToString();
        return string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(root)),folder,StringComparison.OrdinalIgnoreCase)
            ?root:Path.Combine(root,folder);
    }

    public static void Prepare(Job job,HttpResponseMessage? response=null){
        // Existing partial transfers must always use their original name and staging directory.
        if(job.Parts!=0||job.Complete)return;
        string name=job.Name;
        string? mime=response?.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
        if(response!=null){
            var header=response.Content.Headers.ContentDisposition;
            var raw=header?.FileNameStar??header?.FileName;
            if(!string.IsNullOrWhiteSpace(raw)){
                var suggested=Job.Safe(Path.GetFileName(raw.Trim('"')));
                if(!Path.HasExtension(name) || Path.GetExtension(name).Equals(Path.GetExtension(suggested),StringComparison.OrdinalIgnoreCase)
                    || (IsEndpoint(name) && Classify(suggested) is not (FileGroup.Other or FileGroup.Programs)))
                    name=suggested;
            }
            if(Classify(name)==FileGroup.Other){
                var ext=Extension(mime);
                if(ext!="" && (!Path.HasExtension(name)||IsEndpoint(name)||Path.GetExtension(name).Equals(".bin",StringComparison.OrdinalIgnoreCase)))
                    name=Path.ChangeExtension(name,ext);
            }
        }
        var group=Classify(name);
        if(group==FileGroup.Other && mime!=null){
            group=Classify("file"+Extension(mime));
            if(group==FileGroup.Other)group=mime switch {
                "application/x-msdownload" or "application/x-msdos-program" or "application/vnd.microsoft.portable-executable" or "application/x-msi" or "application/vnd.android.package-archive"=>FileGroup.Programs,
                _ when mime.StartsWith("video/")=>FileGroup.Video,
                _ when mime.StartsWith("image/")=>FileGroup.Pictures,
                _ when mime.StartsWith("audio/")=>FileGroup.Music,
                _=>FileGroup.Other
            };
        }
        var target=job.SortByType?Destination(job.Folder,group):job.Folder;
        Directory.CreateDirectory(target);
        if(job.CustomStem is string stem){
            var ext=Path.GetExtension(name);
            name=Job.Safe(stem)+ext;
            job.CustomStem=null;
        }
        job.Name=name;
        job.Group=group;
        job.Folder=target;
        job.SortByType=false;
    }
}
