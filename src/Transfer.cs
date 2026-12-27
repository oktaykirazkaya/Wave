using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;

namespace Akis;

public class Job
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Url { get; set; } = "";
    [JsonIgnore] public string? Origin { get; set; }
    [JsonIgnore] public string? Referer { get; set; }
    public string Folder { get; set; } = "";
    public string Name { get; set; } = "";
    public string? CustomStem {get;set;}
    public bool SortByType {get;set;}
    public FileGroup? Group {get;set;}
    public string? Validator { get; set; }
    public long Total { get; set; }
    public int Parts { get; set; }
    public bool Complete { get; set; }
    public DateTime? Scheduled {get;set;}
    public int Priority {get;set;}
    public int Rate {get;set;}
    public bool Pinned {get;set;}
    public bool Reviewed {get;set;}
    public DateTime? FinishedAt {get;set;}
    public int EffectiveRate(int global)=>Rate<=0?global:global<=0?Rate:Math.Min(global,Rate);
    internal double NextSlot;
    public int Quality {get;set;} = -1;
    public string? Capture;
    public long Received;
    internal Transfer.Body? PausedBody;
    public int SavedVideoTenths {get;set;}=-1;
    public bool SavedVideoEstimate {get;set;}
    public long SavedVideoBytes {get;set;}
    public void CloseBody(){PausedBody?.Dispose();PausedBody=null;}
    public bool CanRenew(string address){
        if(!Valid(address)||!Valid(Url)||Media.IsStream(address))return false;
        if(Quality>=0)return false;
        if(Validator==null&&Parts==1)return true; // Replay and compare the entire prefix.
        return Validator?.StartsWith('"')==true &&
            new Uri(Url).GetLeftPart(UriPartial.Path)==new Uri(address).GetLeftPart(UriPartial.Path);
    }
    public readonly long[] SegmentBytes=new long[4];
    public long Previous;
    public double Speed;
    public volatile int Retry;
    public volatile int VideoSeconds;
    public volatile int VideoTenths=-1;
    public volatile bool ProcessingVideo;
    public volatile bool VideoEstimate;
    [JsonIgnore] public double Fraction=>Complete?1:Quality>=0?VideoTenths/1000d:Total>0?Math.Clamp((double)Received/Total,0,1):-1;
    [JsonIgnore] public string ProgressText=>Fraction<0?"—":(Quality>=0 && VideoEstimate && !Complete?"≈":"")+$"{Fraction*100:0.#}%";
    public string State = "Sırada";
    public string? Error;
    public CancellationTokenSource? Stop;
    [JsonIgnore] public string DisplayName => CustomStem==null?Name:CustomStem+Path.GetExtension(Name);
    [JsonIgnore] public string Target => Path.Combine(Folder, DisplayName);
    public string Part(int i) => Path.Combine(Folder, $".akis-{Id}-{i}.part");
    public long Size(int i) => File.Exists(Part(i)) ? new FileInfo(Part(i)).Length : 0;
    public void ClearParts()
    {
        CloseBody();
        if(Quality>=0)Media.Discard(this);
        for (int i = 0; i <= 4; i++) File.Delete(Part(i));
    }

    public static bool Valid(string s) => Uri.TryCreate(s, UriKind.Absolute, out var u)
        && u.Scheme is "https" or "http" && u.UserInfo.Length == 0 && s.Length <= 16384;
    public static string Safe(string raw)
    {
        var name = new string(raw.Trim('"').Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).Take(160).ToArray()).Trim(' ', '.');
        if (name.Length == 0) return "indirme";
        if (System.Text.RegularExpressions.Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d)\s*(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) name = "_" + name;
        return name;
    }
}

public class Transfer(HttpClient client)
{
    public const string Changed="Dosya veya aralık desteği değişti. Parçalar korundu. Ayrıntılar’dan bağlantıyı kontrol et.";
    // A server without Range can still resume the same open stream. Keep at most
    // one outstanding read per paused file and commit it only after resume.
    internal sealed class Body(HttpResponseMessage response,Stream input):IDisposable {
        readonly byte[] buffer=new byte[16384];
        Task<int>? pending;
        public void Dispose(){
            response.Dispose();
            if(pending!=null)_=pending.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
        }
        public async Task CopyTo(Transfer engine,Job j,bool replay,CancellationToken ct){
            await using var file=new FileStream(j.Part(0),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read,16384,true);
            long prefix=replay?file.Length:0;
            if(!replay)file.Position=file.Length;
            j.Previous=j.Received=j.SegmentBytes[0]=file.Length;
            var check=new byte[buffer.Length];
            while(true){
                ct.ThrowIfCancellationRequested();
                pending??=input.ReadAsync(buffer.AsMemory()).AsTask();
                int n;
                try{n=await pending.WaitAsync(TimeSpan.FromSeconds(45),ct);}
                catch(Exception ex) when(ex is IOException or TimeoutException){throw new HttpRequestException("Bağlantı kesildi.",ex);}
                if(n==0)break;
                await engine.Limit(j,n,ct);
                int compare=(int)Math.Min(n,prefix);
                if(compare>0){
                    await file.ReadExactlyAsync(check.AsMemory(0,compare),ct);
                    if(!check.AsSpan(0,compare).SequenceEqual(buffer.AsSpan(0,compare)))throw new IOException(Changed);
                    prefix-=compare;
                }
                if(j.Total>0&&file.Position+n-compare>j.Total)throw new IOException(Changed);
                if(n>compare){
                    await file.WriteAsync(buffer.AsMemory(compare,n-compare),CancellationToken.None);
                    Interlocked.Add(ref j.Received,n-compare);
                    Interlocked.Add(ref j.SegmentBytes[0],n-compare);
                }
                pending=null;
            }
            if(prefix>0||j.Total>0&&file.Length!=j.Total)throw new HttpRequestException("Aktarım yarıda kesildi.");
            j.Total=file.Length;
        }
    }
    async Task Single(Job j,Body body,bool replay,CancellationToken ct){
        j.PausedBody=null;
        try{await body.CopyTo(this,j,replay,ct);}
        catch(OperationCanceledException) when(ct.IsCancellationRequested&&!replay){
            j.PausedBody=body;
            throw;
        }finally{if(j.PausedBody==null)body.Dispose();}
    }
    public volatile int Kbps;
    readonly object gate=new();
    double next;
    async Task Limit(Job job,int bytes,CancellationToken ct) {
        double wait;
        lock(gate){
            int rate=Kbps;
            long now=Environment.TickCount64;
            next=rate<=0?now:Math.Max(next,now)+bytes*1000d/(1024d*rate);
            job.NextSlot=job.Rate<=0?now:Math.Max(job.NextSlot,now)+bytes*1000d/(1024d*job.Rate);
            wait=Math.Max(next,job.NextSlot)-now;
        }
        await Task.Delay((int)wait,ct);
    }
    static string? Tag(HttpResponseMessage r) => r.Headers.ETag is { IsWeak:false } t
        ? t.ToString() : r.Content.Headers.LastModified?.ToString("R");

    async Task<HttpResponseMessage> Fetch(Job j, long? start, long? end, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, j.Url);
        if(j.Referer!=null)req.Headers.Referrer=new Uri(j.Referer);
        if(j.Origin!=null)req.Headers.Add("Origin",j.Origin);
        req.Headers.UserAgent.ParseAdd("WaveDownloadManager/0.4");
        req.Headers.AcceptEncoding.ParseAdd("identity");
        if (start != null) {
            req.Headers.Range = new RangeHeaderValue(start, end);
            if (end != 0 && j.Validator != null) req.Headers.IfRange = RangeConditionHeaderValue.Parse(j.Validator);
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(40));
        return await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
    }

    async Task Copy(Job j, HttpResponseMessage r, int index, long expected, CancellationToken ct)
    {
        await using var input = await r.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(j.Part(index), FileMode.Append, FileAccess.Write, FileShare.Read, 65536, true);
        var buffer = new byte[16384];
        long count = 0;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        while (true) {
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            int n;
            try { n = await input.ReadAsync(buffer.AsMemory(0,j.EffectiveRate(Kbps) is >0 and <64?Math.Max(256,j.EffectiveRate(Kbps)*256):buffer.Length), timeout.Token); }
            catch(IOException e) { throw new HttpRequestException("Bağlantı kesildi.",e); }
            if (n == 0) break;
            count += n;
            if (expected >= 0 && count > expected) throw new IOException("Beklenmeyen veri boyutu.");
            timeout.CancelAfter(Timeout.Infinite);
            await Limit(j,n,ct);
            await output.WriteAsync(buffer.AsMemory(0,n), ct);
            Interlocked.Add(ref j.SegmentBytes[index], n);
            Interlocked.Add(ref j.Received, n);
        }
        if (expected >= 0 && count != expected) throw new HttpRequestException("Aktarım yarıda kesildi.");
    }

    static bool Transient(Exception e) => e is OperationCanceledException ||
        e is HttpRequestException { StatusCode: null or HttpStatusCode.RequestTimeout
            or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout or HttpStatusCode.InternalServerError };

    public async Task Run(Job j, Action save, CancellationToken ct)
    {
        for(int attempt=0;;attempt++) {
            ct.ThrowIfCancellationRequested();
            try { await Download(j,save,ct); return; }
            catch(Exception e) when(attempt<2 && !j.Complete && !ct.IsCancellationRequested && Transient(e)) {
                j.Retry=attempt+1;
                try { await Task.Delay(TimeSpan.FromSeconds(2 << attempt),ct); }
                finally { j.Retry=0; }
            }
        }
    }

    static void Check(HttpResponseMessage r) {
        if(r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new HttpRequestException($"HTTP {(int)r.StatusCode} · Erişim reddedildi. Oturum açıp bağlantıyı yenileyin veya tarayıcıda kaydedin.",null,r.StatusCode);
        r.EnsureSuccessStatusCode();
    }

    async Task<bool> TryPlaylist(Job j,HttpResponseMessage response,Action save,CancellationToken ct)
    {
        if(j.Parts!=0 || !response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant()
            is not ("application/vnd.apple.mpegurl" or "application/x-mpegurl" or "application/mpegurl"
                or "application/dash+xml" or "audio/mpegurl" or "audio/x-mpegurl"))return false;
        response.Dispose();
        j.Quality=0;
        j.Name=Path.ChangeExtension(j.Name,".mkv");
        save();
        await Media.Run(j,j.EffectiveRate(Kbps),ct);
        return true;
    }

    async Task Download(Job j, Action save, CancellationToken ct)
    {
        Directory.CreateDirectory(j.Folder);
        // The socket is positioned after the exact prefix we wrote before pause.
        if(j.PausedBody!=null&&j.Size(0)!=j.Received)j.CloseBody();
        if(j.PausedBody is Body held){
            await Single(j,held,false,ct);
            ct.ThrowIfCancellationRequested();
            Finish(j,j.Part(0));return;
        }
        var probe = await Fetch(j,0,0,ct);
        if(probe.StatusCode==HttpStatusCode.OK){
            await FullResponse(j,probe,save,ct);return;
        }
        using var releaseProbe=probe;
        if (probe.StatusCode is not (HttpStatusCode.RequestedRangeNotSatisfiable or HttpStatusCode.BadRequest or HttpStatusCode.NotImplemented))
            Check(probe);
        if(await TryPlaylist(j,probe,save,ct))return;
        var range = probe.Content.Headers.ContentRange;
        var tag = Tag(probe);
        bool hasParts=Enumerable.Range(0,j.Parts).Any(i=>j.Size(i)>0);
        if (probe.StatusCode == HttpStatusCode.PartialContent && range is { From:0, To:0, Length: > 1 } && tag != null && !(hasParts&&j.Validator==null))
        {
            DownloadFolders.Prepare(j,probe);
            long length = range.Length.Value;
            int parts = length >= 4*1024*1024 ? 4 : 1;
            if (j.Total != length || j.Validator != tag || j.Parts != parts){
                if(hasParts)throw new IOException(Changed);
                j.ClearParts();
            }
            j.Validator = tag;
            j.Total = length;
            j.Parts = parts;
            long step = length / parts;
            long saved = 0;
            for (int i=0; i<parts; i++) {
                if (j.Size(i) > (i==parts-1 ? length-step*i : step)) throw new IOException(Changed);
                saved += j.SegmentBytes[i]=j.Size(i);
            }
            j.Previous = j.Received = saved;
            save();
            await Task.WhenAll(Enumerable.Range(0,parts).Select(async i => {
                long start = step*i + j.Size(i);
                long end = (i==parts-1 ? length : step*(i+1))-1;
                if (start > end) return;
                using var r = await Fetch(j,start,end,ct);
                Check(r);
                var cr = r.Content.Headers.ContentRange;
                if (r.StatusCode != HttpStatusCode.PartialContent || cr?.From!=start || cr.To!=end || cr.Length!=length || Tag(r)!=tag)
                    throw new IOException("Sunucu dosyayı veya istenen aralığı değiştirdi. Yeniden deneyin.");
                await Copy(j,r,i,end-start+1,ct);
            }));
        }
        else {
            await FullResponse(j,await Fetch(j,null,null,ct),save,ct);return;
        }
        if (j.Total!=j.Received) throw new IOException("Dosya boyutu doğrulanamadı.");
        if (j.Parts>1) {
            await using var dest = new FileStream(j.Part(4),FileMode.Create,FileAccess.Write,FileShare.None,65536,true);
            for(int i=0;i<j.Parts;i++) {
                await using var source=File.OpenRead(j.Part(i));
                await source.CopyToAsync(dest,ct);
            }
        }
        ct.ThrowIfCancellationRequested();
        Finish(j,j.Part(j.Parts>1?4:0));
    }
    async Task FullResponse(Job j,HttpResponseMessage r,Action save,CancellationToken ct){
        try{
            Check(r);
            if(r.StatusCode!=HttpStatusCode.OK)throw new IOException("Dosya yanıtı geçersiz.");
            if(await TryPlaylist(j,r,save,ct))return;
            DownloadFolders.Prepare(j,r);
            long length=r.Content.Headers.ContentLength??0;
            bool replay=j.Parts>0&&Enumerable.Range(0,j.Parts).Any(i=>j.Size(i)>0);
            if(replay&&(j.Parts!=1||j.Validator!=null||length>0&&j.Total>0&&j.Total!=length))throw new IOException(Changed);
            if(!replay)j.ClearParts();
            j.Validator=null;j.Total=length;j.Parts=1;
            save();
            var body=new Body(r,await r.Content.ReadAsStreamAsync(ct));
            await Single(j,body,replay,ct);
            ct.ThrowIfCancellationRequested();
            Finish(j,j.Part(0));
        }finally{if(j.PausedBody==null)r.Dispose();}
    }
    public static void Finish(Job j,string source){
        string original=j.Name;
        for(int i=1;;i++) {
            try { File.Move(source,j.Target); break; }
            catch(IOException) when(File.Exists(j.Target)) {
                j.Name=$"{Path.GetFileNameWithoutExtension(original)} ({i}){Path.GetExtension(original)}";
            }
        }
        j.Complete=true;
        try { j.ClearParts(); } catch(IOException) { }
    }
}
