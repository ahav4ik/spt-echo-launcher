using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;

namespace SptLauncher.Services;

/// <summary>
/// Клиент launcher-API сервера SPT 4.x. Повторяет протокол официального лаунчера:
/// https://адрес/launcher/v2/*, тела и ответы — JSON, сжатый zlib, самоподписанный сертификат.
/// </summary>
public sealed class SptApi : IDisposable
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public string Address { get; }

    public string? PendingFingerprint {get;private set;}
    public SptApi(string address, Settings settings)
    {
        if (!Settings.GoodAddress(address)) throw new ArgumentException(Loc.Message("Invalid server address."));
        Address = address;
        bool loopback=Net.Loopback(address);
        string? expected=settings.TrustedServers.GetValueOrDefault(address);
        string certFile=Path.Combine(settings.Runtime,"user","certs","server.crt");
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (_, cert, _, errors) =>
            {
                if(cert is null) return false;
                var digest=cert.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256);
                if (loopback && File.Exists(certFile))
                {
                    using var local=System.Security.Cryptography.X509Certificates.X509Certificate2.CreateFromPem(File.ReadAllText(certFile));
                    return digest==local.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256);
                }
                if (expected is null && errors==System.Net.Security.SslPolicyErrors.None) return true;
                if (digest==expected) return true;
                PendingFingerprint=digest;
                return false;
            },
            UseCookies = false,
            // сервер локальный: системный прокси/VPN тут только мешает
            // (иначе запрос к 127.0.0.1 может улететь в прокси и не вернуться)
            UseProxy = false,
        };
        _http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://" + address),
            Timeout = TimeSpan.FromSeconds(10),
        };
    }

    /// <summary>Почему последний ping не удался — показываем в окне ошибки, чтобы было видно причину.</summary>
    public string? LastPingError { get; private set; }

    public async Task<bool> PingAsync()
    {
        try
        {
            using var timeout=new CancellationTokenSource(_http.Timeout);
            using var resp = await _http.GetAsync("/launcher/v2/ping",HttpCompletionOption.ResponseHeadersRead,timeout.Token);
            if (!resp.IsSuccessStatusCode)
            {
                LastPingError = $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}";
                return false;
            }

            var r = Deserialize<SptResponse<string>>(await ReadBodyAsync(resp.Content,timeout.Token),timeout.Token);
            if (r.Response == "Pong!")
            {
                LastPingError = null;
                return true;
            }

            LastPingError = $"unexpected answer: {r.Response}";
            return false;
        }
        catch (TaskCanceledException)
        {
            LastPingError = Loc.T("pingTimeout");
            return false;
        }
        catch (Exception ex)
        {
            // самая глубокая причина обычно самая понятная: «connection refused», ошибка TLS и т.п.
            var inner = ex;
            while (inner.InnerException is not null) inner = inner.InnerException;
            LastPingError = inner == ex
                ? $"{ex.GetType().Name}: {ex.Message}"
                : $"{ex.GetType().Name}: {ex.Message} → {inner.GetType().Name}: {inner.Message}";
            return false;
        }
    }

    public async Task<List<ModPage>> GetPagesAsync() =>
        (await GetAsync<SptResponse<List<ModPage>>>("/launcher/v2/mod-pages")).Response ?? [];

    public async Task<string?> GetVersionAsync() =>
        (await GetAsync<SptResponse<string>>("/launcher/v2/version")).Response;

    public async Task<List<MiniProfile>> GetProfilesAsync() =>
        (await GetAsync<SptResponse<List<MiniProfile>>>("/launcher/v2/profiles")).Response ?? [];

    /// <summary>Издания профиля: имя → описание.</summary>
    public async Task<Dictionary<string, string>> GetEditionsAsync() =>
        (await GetAsync<SptResponse<Dictionary<string, string>>>("/launcher/v2/types")).Response ?? [];

    public async Task<bool> LoginAsync(string username) =>
        (await PutAsync<SptResponse<bool>>("/launcher/v2/login", new { username })).Response;

    public async Task<MiniProfile?> GetProfileAsync(string username) =>
        (await PutAsync<SptResponse<MiniProfile>>("/launcher/v2/profile", new { username })).Response;

    // SPT 4.1.6 returns Profiles as part of each mutation, including rejected requests.
    public Task<SptProfilesChangedResponse> RegisterAsync(string username, string edition) =>
        PutAsync<SptProfilesChangedResponse>("/launcher/v2/register", new { username, edition });

    public async Task<SptProfilesChangedResponse> ChangeProfileAsync(MiniProfile target,bool wipe)
    {
        if (!Net.Loopback(Address)) throw new InvalidOperationException(Loc.Message("Local only"));
        var p=await GetProfileAsync(target.Username);
        if (p is null || p.Username!=target.Username || p.ProfileId!=target.ProfileId || p.Edition!=target.Edition)
            throw new InvalidOperationException(Loc.Message("Profile changed. Refresh."));
        return wipe
            ? await PutAsync<SptProfilesChangedResponse>("/launcher/v2/wipe",new { username=p.Username,edition=p.Edition })
            : await PutAsync<SptProfilesChangedResponse>("/launcher/v2/remove",new { username=p.Username });
    }

    public Task<List<BundleManifestItem>> GetBundlesAsync() => GetAsync<List<BundleManifestItem>>("/singleplayer/bundles");

    private async Task<T> GetAsync<T>(string url)
    {
        using var timeout=new CancellationTokenSource(_http.Timeout);
        using var resp=await _http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
        resp.EnsureSuccessStatusCode();
        return Deserialize<T>(await ReadBodyAsync(resp.Content,timeout.Token),timeout.Token);
    }

    private async Task<T> PutAsync<T>(string url, object body)
    {
        var json=JsonSerializer.SerializeToUtf8Bytes(body);
        using var request=new HttpRequestMessage(HttpMethod.Put,url){Content=new ByteArrayContent(Zlib.Compress(json))};
        using var timeout=new CancellationTokenSource(_http.Timeout);
        using var resp=await _http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
        resp.EnsureSuccessStatusCode();
        return Deserialize<T>(await ReadBodyAsync(resp.Content,timeout.Token),timeout.Token);
    }

    private const int WireLimit=32*1024*1024;
    private const int ExpandedLimit=64*1024*1024;

    private static async Task<byte[]> ReadBodyAsync(HttpContent content,CancellationToken token)
    {
        if(content.Headers.ContentLength>WireLimit)throw new InvalidDataException(Loc.T("responseTooLarge"));
        await using var stream=await content.ReadAsStreamAsync(token);
        using var output=new MemoryStream();
        var buffer=new byte[64*1024];
        int count;
        while((count=await stream.ReadAsync(buffer,token))!=0)
        {
            if(output.Length+count>WireLimit)throw new InvalidDataException(Loc.T("responseTooLarge"));
            output.Write(buffer,0,count);
        }
        return output.ToArray();
    }

    private static T Deserialize<T>(byte[] bytes,CancellationToken token) =>
        JsonSerializer.Deserialize<T>(Zlib.TryDecompress(bytes,token),Json)
        ?? throw new InvalidDataException(Loc.Message("Empty server response."));

    public void Dispose() => _http.Dispose();

    private static class Zlib
    {
        public static byte[] Compress(byte[] data)
        {
            using var ms = new MemoryStream();
            using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, leaveOpen: true))
                z.Write(data);
            return ms.ToArray();
        }

        /// <summary>Распаковывает zlib; если это не zlib — возвращает как есть.</summary>
        public static byte[] TryDecompress(byte[] data,CancellationToken token)
        {
            // The SPT API accepts both uncompressed JSON and RFC 1950 responses.
            if(data.Length<2 || (data[0]&15)!=8 || (((data[0]<<8)|data[1])%31)!=0)return data;
            using var input=new MemoryStream(data);
            using var z=new ZLibStream(input,CompressionMode.Decompress);
            using var output=new MemoryStream();
            var buffer=new byte[64*1024];
            int count;
            while((count=z.Read(buffer,0,buffer.Length))!=0)
            {
                token.ThrowIfCancellationRequested();
                if(output.Length+count>ExpandedLimit)throw new InvalidDataException(Loc.T("responseTooLarge"));
                output.Write(buffer,0,count);
            }
            return output.ToArray();
        }
    }
}
