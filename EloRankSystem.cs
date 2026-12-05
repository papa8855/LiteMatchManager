using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.UserMessages;
using CounterStrikeSharp.API.Modules.Utils;
using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LiteMatchManager;

// =========================================
// Elo 設定結構 (對應 LiteMatchManager.json 的 EloSettings)
// =========================================
public sealed class EloSettingsConfig
{
    [JsonPropertyName("EloSystemEnabled")] public bool EloSystemEnabled { get; set; } = true;
    [JsonPropertyName("ShowTabEloScore")] public bool ShowTabEloScore { get; set; } = true;
    [JsonPropertyName("StatsApiUrl")] public string StatsApiUrl { get; set; } = "https://c2t.clouds.tw/1v1/api_elo.php";
    [JsonPropertyName("StatsApiKey")] public string StatsApiKey { get; set; } = "TW_CS_Secret_2026";
    [JsonPropertyName("ClanTag_TierS")] public string ClanTag_TierS { get; set; } = " 傳 奇";
    [JsonPropertyName("ClanTag_TierA")] public string ClanTag_TierA { get; set; } = " 頂 尖";
    [JsonPropertyName("ClanTag_TierB")] public string ClanTag_TierB { get; set; } = " 菁 英 ";
    [JsonPropertyName("ClanTag_TierC")] public string ClanTag_TierC { get; set; } = " 專 業 ";
    [JsonPropertyName("ClanTag_TierD")] public string ClanTag_TierD { get; set; } = " 菜 鳥 ";
}

// =========================================
// 遠端 PHP Elo API 傳輸與回傳結構
// =========================================
public sealed class EloPlayerMatchStat
{
    [JsonPropertyName("steamid")] public string SteamId { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("kills")] public int Kills { get; set; }
    [JsonPropertyName("deaths")] public int Deaths { get; set; }
    [JsonPropertyName("hs")] public int Hs { get; set; }
    [JsonPropertyName("online")] public bool Online { get; set; } = true;
}

public sealed class EloPlayerResult
{
    [JsonPropertyName("steamid")] public string SteamId { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("old_elo")] public int OldElo { get; set; }
    [JsonPropertyName("new_elo")] public int NewElo { get; set; }
    [JsonPropertyName("delta")] public int Delta { get; set; }
    [JsonPropertyName("rank")] public string Rank { get; set; } = "";
    [JsonPropertyName("hs_rate")] public double HsRate { get; set; }
}

public sealed class EloReportPayload
{
    [JsonPropertyName("api_key")] public string ApiKey { get; set; } = "";
    [JsonPropertyName("match_id")] public string MatchId { get; set; } = "";
    [JsonPropertyName("map_name")] public string MapName { get; set; } = "";
    [JsonPropertyName("mode")] public string Mode { get; set; } = "1v1";
    [JsonPropertyName("target_score")] public int TargetScore { get; set; } = 30;
    [JsonPropertyName("winner_score")] public int WinnerScore { get; set; }
    [JsonPropertyName("loser_score")] public int LoserScore { get; set; }

    [JsonPropertyName("winner_steamid")] public string WinnerSteamId { get; set; } = "";
    [JsonPropertyName("winner_name")] public string WinnerName { get; set; } = "";
    [JsonPropertyName("winner_kills")] public int WinnerKills { get; set; }
    [JsonPropertyName("winner_hs")] public int WinnerHs { get; set; }
    [JsonPropertyName("loser_steamid")] public string LoserSteamId { get; set; } = "";
    [JsonPropertyName("loser_name")] public string LoserName { get; set; } = "";
    [JsonPropertyName("loser_kills")] public int LoserKills { get; set; }
    [JsonPropertyName("loser_hs")] public int LoserHs { get; set; }

    [JsonPropertyName("winners")] public List<EloPlayerMatchStat> Winners { get; set; } = [];
    [JsonPropertyName("losers")] public List<EloPlayerMatchStat> Losers { get; set; } = [];
}

public sealed class EloReportResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("duplicate")] public bool Duplicate { get; set; }
    [JsonPropertyName("mode")] public string Mode { get; set; } = "1v1";

    [JsonPropertyName("winner_old_elo")] public int WinnerOldElo { get; set; }
    [JsonPropertyName("winner_new_elo")] public int WinnerNewElo { get; set; }
    [JsonPropertyName("winner_delta")] public int WinnerDelta { get; set; }
    [JsonPropertyName("winner_rank")] public string WinnerRank { get; set; } = "";
    [JsonPropertyName("winner_hs_rate")] public double WinnerHsRate { get; set; }
    [JsonPropertyName("loser_old_elo")] public int LoserOldElo { get; set; }
    [JsonPropertyName("loser_new_elo")] public int LoserNewElo { get; set; }
    [JsonPropertyName("loser_delta")] public int LoserDelta { get; set; }
    [JsonPropertyName("loser_rank")] public string LoserRank { get; set; } = "";
    [JsonPropertyName("loser_hs_rate")] public double LoserHsRate { get; set; }

    [JsonPropertyName("winners")] public List<EloPlayerResult>? Winners { get; set; }
    [JsonPropertyName("losers")] public List<EloPlayerResult>? Losers { get; set; }
}

public sealed class EloQueryResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("found")] public bool Found { get; set; }
    [JsonPropertyName("rank_pos")] public int RankPos { get; set; }
    [JsonPropertyName("elo")] public int Elo { get; set; }
    [JsonPropertyName("rank_title")] public string RankTitle { get; set; } = "";
    [JsonPropertyName("wins")] public int Wins { get; set; }
    [JsonPropertyName("losses")] public int Losses { get; set; }
    [JsonPropertyName("win_rate")] public double WinRate { get; set; }
    [JsonPropertyName("hs_rate")] public double HsRate { get; set; }
}

public sealed class EloTopPlayerItem
{
    [JsonPropertyName("rank_pos")] public int RankPos { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("elo")] public int Elo { get; set; }
    [JsonPropertyName("rank_title")] public string RankTitle { get; set; } = "";
}

public sealed class EloTopResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("top_players")] public List<EloTopPlayerItem>? TopPlayers { get; set; }
}

// 【.NET 10 0-GC JSON Source Generator】
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(EloReportPayload))]
[JsonSerializable(typeof(EloReportResponse))]
[JsonSerializable(typeof(EloQueryResponse))]
[JsonSerializable(typeof(EloTopResponse))]
internal partial class EloJsonContext : JsonSerializerContext
{
}

public partial class LiteMatchManager
{
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();
    private static readonly System.Net.Http.Headers.MediaTypeHeaderValue JsonMediaType = new("application/json");

    private static HttpClient CreateHttpClient()
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 6,
            ConnectTimeout = TimeSpan.FromSeconds(5),
            AutomaticDecompression = DecompressionMethods.All,
            ConnectCallback = static async (context, cancellationToken) =>
            {
                IPAddress[] addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken).ConfigureAwait(false);
                if (addresses.Length == 0)
                    throw new SocketException((int)SocketError.HostNotFound);

                Exception? lastException = null;
                for (int pass = 0; pass < 2; pass++)
                {
                    bool wantIpv4 = (pass == 0);
                    for (int i = 0; i < addresses.Length; i++)
                    {
                        IPAddress ip = addresses[i];
                        bool isIpv4 = ip.AddressFamily == AddressFamily.InterNetwork;
                        if (isIpv4 != wantIpv4) continue;

                        var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                        {
                            NoDelay = true
                        };
                        try
                        {
                            await socket.ConnectAsync(new IPEndPoint(ip, context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                            return new NetworkStream(socket, ownsSocket: true);
                        }
                        catch (Exception ex)
                        {
                            socket.Dispose();
                            lastException = ex;
                            if (cancellationToken.IsCancellationRequested) throw;
                        }
                    }
                }
                throw lastException ?? new SocketException((int)SocketError.HostNotFound);
            }
        };

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10),
            DefaultRequestVersion = HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
        };
        client.DefaultRequestHeaders.ExpectContinue = false;
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36");
        return client;
    }

    private static async Task<T?> ReadJsonZeroGcAsync<T>(HttpContent content, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
    {
        await using var stream = await content.ReadAsStreamAsync().ConfigureAwait(false);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(4096);
        try
        {
            int totalRead = 0;
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(totalRead, buffer.Length - totalRead)).ConfigureAwait(false)) > 0)
            {
                totalRead += bytesRead;
                if (totalRead == buffer.Length)
                {
                    byte[] larger = ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
                    Buffer.BlockCopy(buffer, 0, larger, 0, totalRead);
                    ArrayPool<byte>.Shared.Return(buffer);
                    buffer = larger;
                }
            }
            return totalRead > 0 ? JsonSerializer.Deserialize(buffer.AsSpan(0, totalRead), typeInfo) : default;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static async Task<T?> FetchJsonZeroGcAsync<T>(string url, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
    {
        using var response = await SharedHttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) return default;
        return await ReadJsonZeroGcAsync(response.Content, typeInfo).ConfigureAwait(false);
    }

    private static async Task<(bool Ok, HttpStatusCode StatusCode, T? Data)> PostJsonZeroGcAsync<T>(string url, byte[] jsonBytes, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
            Content = new ByteArrayContent(jsonBytes)
        };
        request.Content.Headers.ContentType = JsonMediaType;

        using var response = await SharedHttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return (false, response.StatusCode, default);
        }

        var data = await ReadJsonZeroGcAsync(response.Content, typeInfo).ConfigureAwait(false);
        return (true, response.StatusCode, data);
    }

    private const sbyte PremierRankType = 11; // CS2 Premier 優先權數字牌模式

    private readonly ConcurrentDictionary<ulong, string> _playerRankClanTag = new();
    private readonly ConcurrentDictionary<ulong, int> _playerEloScore = new();
    private readonly ConcurrentDictionary<ulong, byte> _fetchingClanTags = new();

    private Listeners.OnTick? _scoreboardTickListener;

    private readonly Dictionary<ulong, int> _matchKills = new(8);
    private readonly Dictionary<ulong, int> _matchDeaths = new(8);
    private readonly Dictionary<ulong, int> _matchHeadshots = new(8);

    private readonly Dictionary<ulong, (int Team, string Name)> _matchParticipants = new(8);
    private readonly Dictionary<ulong, (int Team, string Name)> _onlineTeamMapCache = new(8);
    private readonly HashSet<ulong> _initialStarters = new(8);
    private readonly HashSet<ulong> _penalizedLeavers = new(8);
    private readonly HashSet<ulong> _postMatchDisconnected = new(8);

    private bool _hasSubmittedElo = false;

    private sealed class TopCacheEntry(List<EloTopPlayerItem> items, long expireTick)
    {
        public readonly List<EloTopPlayerItem> Items = items;
        public readonly long ExpireTick = expireTick;
    }

    private const float RankQueryCooldownSeconds = 60.0f;
    private const long RankCacheTtlMs = 300_000;
    private const long TopCacheTtlMs = 180_000;

    private readonly Dictionary<ulong, float> _rankQueryCooldown = new(64);
    private readonly ConcurrentDictionary<ulong, (EloQueryResponse Data, long ExpireTick)> _rankMemoryCache = new();
    private readonly ConcurrentDictionary<ulong, Lazy<Task<EloQueryResponse?>>> _inflightRankQueries = new();

    private readonly Dictionary<ulong, float> _topQueryCooldown = new(64);
    private volatile TopCacheEntry? _topMemoryCache = null;
    private readonly object _topFetchLock = new();
    private Task<List<EloTopPlayerItem>?>? _inflightTopTask = null;

    // 由主程式 OnConfigParsed 呼叫：根據 EloSystemEnabled 與 ShowTabEloScore 開關決定啟用或關閉對應功能
    private void OnEloConfigParsed(LiteMatchConfig config)
    {
        if (!config.EloSettings.EloSystemEnabled)
        {
            DisableEloSystemCompletely();
            return;
        }

        if (!config.EloSettings.ShowTabEloScore)
        {
            UnloadEloClanTagSystem();
        }
    }

    private void DisableEloSystemCompletely()
    {
        UnloadEloClanTagSystem();
        _playerRankClanTag.Clear();
        _playerEloScore.Clear();
        _fetchingClanTags.Clear();
        _matchKills.Clear();
        _matchDeaths.Clear();
        _matchHeadshots.Clear();
        _matchParticipants.Clear();
        _onlineTeamMapCache.Clear();
        _initialStarters.Clear();
        _penalizedLeavers.Clear();
        _postMatchDisconnected.Clear();
        _rankQueryCooldown.Clear();
        _rankMemoryCache.Clear();
        _inflightRankQueries.Clear();
        _topQueryCooldown.Clear();
        _topMemoryCache = null;
        lock (_topFetchLock) { _inflightTopTask = null; }
        _hasSubmittedElo = false;
    }

    private void InitEloClanTagSystem()
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        if (!Config.EloSettings.ShowTabEloScore)
        {
            UnloadEloClanTagSystem();
            Console.WriteLine("[LiteMatchManager] Elo 段位標籤系統已啟動 (TAB 優先權數字牌已由設定檔關閉)！");
            return;
        }

        if (CoreConfig.FollowCS2ServerGuidelines)
        {
            Console.WriteLine("[LiteMatchManager] ⚠️ 警告：addons/counterstrikesharp/configs/core.json 中的 FollowCS2ServerGuidelines 為 true，這會導致 TAB 優先權積分無法顯示！請將其改為 false！");
        }

        if (_scoreboardTickListener == null)
        {
            _scoreboardTickListener = MaintainScoreboardRanksMemory;
            RegisterListener(_scoreboardTickListener);
        }

        Console.WriteLine("[LiteMatchManager] Elo 段位標籤與 TAB 優先權積分系統 (進服/重進服/結算單次觸發版) 已啟動！");
    }

    private void UnloadEloClanTagSystem()
    {
        if (_scoreboardTickListener != null)
        {
            try
            {
                RemoveListener(_scoreboardTickListener);
            }
            catch { }
            _scoreboardTickListener = null;
        }
    }

    // 僅針對「已定級玩家 (ranking > 0)」維持記憶體數值，未定級玩家直接跳過；平常數值未變時直接 continue (0-GC、0封包)
    private void MaintainScoreboardRanksMemory()
    {
        if (!Config.EloSettings.EloSystemEnabled || !Config.EloSettings.ShowTabEloScore || _isServerShuttingDown || CoreConfig.FollowCS2ServerGuidelines)
            return;

        ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
        for (int i = 0; i < players.Length; i++)
        {
            var controller = players[i];
            if (controller is not { IsValid: true, Handle: not 0, IsBot: false, IsHLTV: false, Connected: PlayerConnectedState.Connected, SteamID: > 0 })
                continue;

            // 未定級 (0) 或尚未查詢完成的玩家直接跳過，不耗費任何資源
            if (!_playerEloScore.TryGetValue(controller.SteamID, out int ranking) || ranking <= 0)
                continue;

            if (controller.CompetitiveWins == 10 &&
                controller.CompetitiveRankType == PremierRankType &&
                controller.CompetitiveRanking == ranking)
            {
                continue;
            }

            controller.CompetitiveWins = 10;
            controller.CompetitiveRankType = PremierRankType;
            controller.CompetitiveRanking = ranking;
            Utilities.SetStateChanged(controller, "CCSPlayerController", "m_iCompetitiveWins");
            Utilities.SetStateChanged(controller, "CCSPlayerController", "m_iCompetitiveRankType");
            Utilities.SetStateChanged(controller, "CCSPlayerController", "m_iCompetitiveRanking");
        }
    }

    // 僅在進服、離開重進服或結算時呼叫，無任何背景定時器
    private void RevealScoreboardRanksOnce()
    {
        if (!Config.EloSettings.EloSystemEnabled || !Config.EloSettings.ShowTabEloScore || _isServerShuttingDown || CoreConfig.FollowCS2ServerGuidelines)
            return;

        if (_serverPlayersCache.Count == 0) return;

        // 先於同幀同步玩家實體的 CompetitiveRanking 記憶體數值，再發送揭露封包確保 100% 同幀到位
        MaintainScoreboardRanksMemory();

        try
        {
            using UserMessage message = UserMessage.FromPartialName("ServerRankRevealAll");
            message.Recipients.AddAllPlayers();
            message.Send();
        }
        catch { }
    }

    private string GetConfiguredClanTagByElo(int elo)
    {
        var eloCfg = Config.EloSettings;
        if (elo >= 1800) return eloCfg.ClanTag_TierS ?? "";
        if (elo >= 1500) return eloCfg.ClanTag_TierA ?? "";
        if (elo >= 1250) return eloCfg.ClanTag_TierB ?? "";
        if (elo >= 1000) return eloCfg.ClanTag_TierC ?? "";
        return eloCfg.ClanTag_TierD ?? "";
    }

    private void ApplyPlayerRankClanTag(CCSPlayerController? player)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;
        if (player is not { IsValid: true, Handle: not 0, IsBot: false, IsHLTV: false, Connected: PlayerConnectedState.Connected, SteamID: > 0 })
            return;

        string targetTag = _playerRankClanTag.TryGetValue(player.SteamID, out string? savedTag) && !string.IsNullOrEmpty(savedTag)
            ? savedTag
            : "";

        if (player.Clan != targetTag)
        {
            player.Clan = targetTag;
            Utilities.SetStateChanged(player, "CCSPlayerController", "m_szClan");
        }
    }

    private void ApplyPlayerRankClanTagBySteamId(ulong steamId)
    {
        if (!Config.EloSettings.EloSystemEnabled || _isServerShuttingDown || steamId == 0) return;

        ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
        for (int i = 0; i < players.Length; i++)
        {
            var p = players[i];
            if (p is { IsValid: true, Handle: not 0, IsBot: false, SteamID: var sid } && sid == steamId)
            {
                ApplyPlayerRankClanTag(p);

                // 只有開啟 TAB 顯示且為已定級玩家 (Elo > 0) 才觸發單次計分板揭露
                if (Config.EloSettings.ShowTabEloScore && _playerEloScore.TryGetValue(steamId, out int elo) && elo > 0)
                {
                    RevealScoreboardRanksOnce();
                }
                break;
            }
        }
    }

    // 僅更新目前仍在線上的玩家快取與標籤，避免離線玩家殘留過期快取；回傳是否需要揭露 TAB
    private bool UpdateOnlinePlayerEloCache(ulong steamId, int newElo, bool revealImmediately = true)
    {
        if (!Config.EloSettings.EloSystemEnabled || _isServerShuttingDown || steamId == 0) return false;

        ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
        for (int i = 0; i < players.Length; i++)
        {
            var p = players[i];
            if (p is { IsValid: true, Handle: not 0, IsBot: false, Connected: PlayerConnectedState.Connected, SteamID: var sid } && sid == steamId)
            {
                _playerRankClanTag[steamId] = GetConfiguredClanTagByElo(newElo);
                _playerEloScore[steamId] = Math.Max(1, newElo);
                ApplyPlayerRankClanTag(p);
                bool needReveal = Config.EloSettings.ShowTabEloScore && newElo > 0;
                if (needReveal && revealImmediately)
                {
                    RevealScoreboardRanksOnce();
                }
                return needReveal;
            }
        }
        return false;
    }

    private void FetchPlayerClanTagOnConnect(CCSPlayerController? player)
    {
        if (!Config.EloSettings.EloSystemEnabled || _isServerShuttingDown) return;
        if (player is not { IsValid: true, Handle: not 0, IsBot: false, IsHLTV: false, SteamID: > 0 }) return;
        if (string.IsNullOrWhiteSpace(Config.EloSettings.StatsApiUrl)) return;

        ulong steamId = player.SteamID;

        if (_playerRankClanTag.ContainsKey(steamId) && _playerEloScore.ContainsKey(steamId))
        {
            ApplyPlayerRankClanTag(player);
            if (Config.EloSettings.ShowTabEloScore && _playerEloScore.TryGetValue(steamId, out int elo) && elo > 0)
            {
                RevealScoreboardRanksOnce();
            }
            return;
        }

        if (!_fetchingClanTags.TryAdd(steamId, 1)) return;

        string apiUrl = Config.EloSettings.StatsApiUrl;
        _ = Task.Run(async () =>
        {
            try
            {
                if (!Config.EloSettings.EloSystemEnabled) return;

                var result = await GetOrStartRankQueryAsync(steamId, apiUrl, maxRetries: 2, logError: false).ConfigureAwait(false);
                if (result is not { Success: true } || !Config.EloSettings.EloSystemEnabled) return;

                _playerRankClanTag[steamId] = result.Found ? GetConfiguredClanTagByElo(result.Elo) : "";
                // 未定級玩家設為 0，不顯示任何牌子
                _playerEloScore[steamId] = result.Found ? Math.Max(1, result.Elo) : 0;

                Server.NextFrame(() => ApplyPlayerRankClanTagBySteamId(steamId));
            }
            catch { }
            finally
            {
                _fetchingClanTags.TryRemove(steamId, out _);
            }
        });
    }

    private Task<EloQueryResponse?> GetOrStartRankQueryAsync(ulong steamId, string apiUrl, int maxRetries, bool logError)
    {
        var lazy = _inflightRankQueries.GetOrAdd(steamId, id =>
        {
            Lazy<Task<EloQueryResponse?>>? self = null;
            self = new Lazy<Task<EloQueryResponse?>>(() => ExecuteRankQueryWithCleanupAsync(id, apiUrl, maxRetries, logError, self!));
            return self;
        });
        return lazy.Value;
    }

    private async Task<EloQueryResponse?> ExecuteRankQueryWithCleanupAsync(ulong steamId, string apiUrl, int maxRetries, bool logError, Lazy<Task<EloQueryResponse?>> selfEntry)
    {
        try
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    if (!Config.EloSettings.EloSystemEnabled) return null;

                    string url = $"{apiUrl}?action=query&steamid={steamId}";
                    var result = await FetchJsonZeroGcAsync(url, EloJsonContext.Default.EloQueryResponse).ConfigureAwait(false);
                    if (result is { Success: true })
                    {
                        _rankMemoryCache[steamId] = (result, Environment.TickCount64 + RankCacheTtlMs);
                        return result;
                    }

                    if (attempt < maxRetries)
                    {
                        await Task.Delay(500).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(500).ConfigureAwait(false);
                    }
                    else if (logError)
                    {
                        Console.WriteLine($"[LiteMatchManager] Rank Query Error: {ex.Message}");
                    }
                }
            }
            return null;
        }
        finally
        {
            _inflightRankQueries.TryRemove(KeyValuePair.Create(steamId, selfEntry));
        }
    }

    private void RemovePlayerClanTagCache(ulong steamId)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;
        _playerRankClanTag.TryRemove(steamId, out _);
        _playerEloScore.TryRemove(steamId, out _);
        _fetchingClanTags.TryRemove(steamId, out _);
        _rankMemoryCache.TryRemove(steamId, out _);
    }

    // 僅歸零擊殺/死亡/爆頭計數，用於 live.cfg 正式開局瞬間清除熱身過渡期殘留人頭
    private void ClearEloLiveKillCounters()
    {
        if (!Config.EloSettings.EloSystemEnabled) return;
        _matchKills.Clear();
        _matchDeaths.Clear();
        _matchHeadshots.Clear();
    }

    // 記錄已打滿 30 勝後、結算事件觸發前提前離開的玩家，防止完賽積分蒸發
    private void RecordPostMatchDisconnect(ulong steamId)
    {
        if (!Config.EloSettings.EloSystemEnabled || steamId == 0) return;
        _postMatchDisconnected.Add(steamId);
    }

    private void ResetEloMatchStats()
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        _matchKills.Clear();
        _matchDeaths.Clear();
        _matchHeadshots.Clear();
        _matchParticipants.Clear();
        _onlineTeamMapCache.Clear();
        _initialStarters.Clear();
        _penalizedLeavers.Clear();
        _postMatchDisconnected.Clear();
        _hasSubmittedElo = false;

        if (_isMatchLive)
        {
            ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p is { IsValid: true, Handle: not 0, IsBot: false, IsHLTV: false, SteamID: > 0, TeamNum: 2 or 3 })
                {
                    if (_readyPlayers.Contains(p.SteamID))
                    {
                        _matchParticipants[p.SteamID] = (p.TeamNum, p.PlayerName ?? "Player");
                        _initialStarters.Add(p.SteamID);
                    }
                }
            }
        }

        if (!_isMatchLive && Server.CurrentTime < 30.0f)
        {
            _rankQueryCooldown.Clear();
            _rankMemoryCache.Clear();
            _topQueryCooldown.Clear();
            _topMemoryCache = null;
        }
    }

    private void RecordEloKill(CCSPlayerController? attacker, CCSPlayerController? victim, bool isHeadshot)
    {
        if (!Config.EloSettings.EloSystemEnabled ||
            (_isCustomModeLocked && !Config.CustomModeSettings.EnableEloInCustomMode) ||
            !_isMatchLive ||
            _isCountdownActive ||
            _waitingForLiveRoundStart ||
            IsWarmupPeriod())
        {
            return;
        }

        if (attacker is { IsValid: true, IsBot: false, SteamID: > 0 } &&
            victim is { IsValid: true } &&
            attacker.SteamID != victim.SteamID)
        {
            ulong aId = attacker.SteamID;
            CollectionsMarshal.GetValueRefOrAddDefault(_matchKills, aId, out _)++;

            if (isHeadshot)
            {
                CollectionsMarshal.GetValueRefOrAddDefault(_matchHeadshots, aId, out _)++;
            }

            if (attacker.TeamNum is 2 or 3)
            {
                ref var aEntry = ref CollectionsMarshal.GetValueRefOrAddDefault(_matchParticipants, aId, out bool aExists);
                if (!aExists)
                {
                    aEntry = (attacker.TeamNum, attacker.PlayerName ?? "Player");
                }
                else if (aEntry.Team != attacker.TeamNum)
                {
                    aEntry.Team = attacker.TeamNum;
                }
            }

            if (!victim.IsBot && victim.SteamID > 0)
            {
                ulong vId = victim.SteamID;
                CollectionsMarshal.GetValueRefOrAddDefault(_matchDeaths, vId, out _)++;

                if (victim.TeamNum is 2 or 3)
                {
                    ref var vEntry = ref CollectionsMarshal.GetValueRefOrAddDefault(_matchParticipants, vId, out bool vExists);
                    if (!vExists)
                    {
                        vEntry = (victim.TeamNum, victim.PlayerName ?? "Player");
                    }
                    else if (vEntry.Team != victim.TeamNum)
                    {
                        vEntry.Team = victim.TeamNum;
                    }
                }
            }
        }
    }

    // =========================================================================
    // 【1v1 & 2v2 見血即罰】：只要正式開局後全場出現第 1 滴血 (總擊殺 >= 1)，中離或跳觀戰立即扣 15 分
    // =========================================================================
    private void HandlePlayerMidMatchAbandon(ulong sid, string? currentName, bool isDisconnect)
    {
        if (!Config.EloSettings.EloSystemEnabled ||
            (_isCustomModeLocked && !Config.CustomModeSettings.EnableEloInCustomMode) ||
            _isServerShuttingDown ||
            _isChangingMap ||
            !_isMatchLive ||
            _isCountdownActive ||
            _waitingForLiveRoundStart ||
            IsWarmupPeriod() ||
            _hasSubmittedElo ||
            sid == 0 ||
            string.IsNullOrWhiteSpace(Config.EloSettings.StatsApiUrl))
        {
            return;
        }

        // 防止同一名玩家單場被重複扣分（例如先跳觀戰已扣 15 分，隨後又退服斷線）
        if (_penalizedLeavers.Contains(sid))
            return;

        // 【見血即罰】：只要全場累計出現 1 殺（代表對戰已正式開始），不論個人是 0 殺 1 死或 0 殺 0 死一律扣 15 分
        int totalMatchKills = 0;
        foreach (var k in _matchKills.Values) totalMatchKills += k;
        if (totalMatchKills < 1)
            return;

        _penalizedLeavers.Add(sid);
        _rankMemoryCache.TryRemove(sid, out _);
        _topMemoryCache = null;

        int kills = _matchKills.GetValueOrDefault(sid);
        int deaths = _matchDeaths.GetValueOrDefault(sid);
        int hs = _matchHeadshots.GetValueOrDefault(sid);

        string pName = _matchParticipants.TryGetValue(sid, out var cached) && !string.IsNullOrEmpty(cached.Name)
            ? cached.Name
            : (!string.IsNullOrEmpty(currentName) ? currentName : "Player");

        var payload = new EloReportPayload
        {
            ApiKey       = Config.EloSettings.StatsApiKey,
            MapName      = Server.MapName ?? "Unknown",
            Mode         = "abandon",
            TargetScore  = Config.MatchSettings.FinalMatchWinScore,
            LoserSteamId = sid.ToString(),
            LoserName    = pName,
            LoserKills   = kills,
            LoserHs      = hs,
            Losers       =
            [
                new EloPlayerMatchStat
                {
                    SteamId = sid.ToString(),
                    Name    = pName,
                    Kills   = kills,
                    Deaths  = deaths,
                    Hs      = hs,
                    Online  = !isDisconnect
                }
            ]
        };

        string apiUrl = Config.EloSettings.StatsApiUrl;
        _ = Task.Run(() => SendAbandonPenaltyAsync(apiUrl, payload, sid));
    }

    private async Task SendAbandonPenaltyAsync(string apiUrl, EloReportPayload payload, ulong leaverSteamId)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        const int maxRetries = 2;
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload, EloJsonContext.Default.EloReportPayload);

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                if (!Config.EloSettings.EloSystemEnabled) return;

                var (ok, _, result) = await PostJsonZeroGcAsync(apiUrl, jsonBytes, EloJsonContext.Default.EloReportResponse).ConfigureAwait(false);
                if (!ok)
                {
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(500).ConfigureAwait(false);
                        continue;
                    }
                    return;
                }

                if (result is not { Success: true } || !Config.EloSettings.EloSystemEnabled) return;

                Server.NextFrame(() =>
                {
                    if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;

                    Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Gold}{payload.LoserName} {ChatColors.White}中途離開對戰 | 段位：{ChatColors.LightBlue}{result.LoserRank} {ChatColors.White}| 積分：{ChatColors.Red}{result.LoserNewElo} - {result.LoserDelta} ▼");
                    UpdateOnlinePlayerEloCache(leaverSteamId, result.LoserNewElo, revealImmediately: true);
                });
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LiteMatchManager] Abandon Penalty API Error (Attempt {attempt}/{maxRetries}): {ex.Message}");
                if (attempt < maxRetries)
                {
                    await Task.Delay(500).ConfigureAwait(false);
                }
            }
        }
    }

    private void TrySubmitEloMatchResult(
        int scoreT,
        int scoreCT,
        int winnerScore,
        int loserScore,
        string winnerName,
        string loserName,
        CCSPlayerController? playerT,
        CCSPlayerController? playerCT)
    {
        if (!Config.EloSettings.EloSystemEnabled ||
            (_isCustomModeLocked && !Config.CustomModeSettings.EnableEloInCustomMode) ||
            _hasSubmittedElo ||
            (_liveMatchTargetPlayers != 2 && _liveMatchTargetPlayers != 4) ||
            winnerScore < Config.MatchSettings.FinalMatchWinScore ||
            scoreT == scoreCT ||
            string.IsNullOrWhiteSpace(Config.EloSettings.StatsApiUrl))
        {
            return;
        }

        _onlineTeamMapCache.Clear();
        ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
        for (int i = 0; i < players.Length; i++)
        {
            var p = players[i];
            if (p is { IsValid: true, Handle: not 0, IsBot: false, IsHLTV: false, Connected: PlayerConnectedState.Connected, SteamID: > 0, TeamNum: 2 or 3 })
            {
                string pName = _matchParticipants.TryGetValue(p.SteamID, out var cached) && !string.IsNullOrEmpty(cached.Name)
                    ? cached.Name
                    : (p.PlayerName ?? "Player");

                _onlineTeamMapCache[p.SteamID] = (p.TeamNum, pName);

                int engagements = _matchKills.GetValueOrDefault(p.SteamID) + _matchDeaths.GetValueOrDefault(p.SteamID);
                if (_initialStarters.Contains(p.SteamID) || engagements >= 3)
                {
                    _matchParticipants[p.SteamID] = (p.TeamNum, pName);
                }
            }
        }

        bool isTWinner = scoreT > scoreCT;
        int winTeam = isTWinner ? 2 : 3;
        int loseTeam = isTWinner ? 3 : 2;
        int maxPerTeam = _liveMatchTargetPlayers == 4 ? 2 : 1;

        var winnersList = new List<EloPlayerMatchStat>(4);
        var losersList = new List<EloPlayerMatchStat>(4);

        foreach (var (sid, info) in _matchParticipants)
        {
            // 已在中途跳車/跳觀戰扣過 15 分的玩家，完賽不再重複參與結算
            if (_penalizedLeavers.Contains(sid)) continue;
            if (info.Team != winTeam && info.Team != loseTeam) continue;

            int k = _matchKills.GetValueOrDefault(sid);
            int d = _matchDeaths.GetValueOrDefault(sid);
            int hs = _matchHeadshots.GetValueOrDefault(sid);
            int engagements = k + d;

            bool isCurrentlyOnline = _onlineTeamMapCache.TryGetValue(sid, out var curInfo) && curInfo.Team == info.Team;
            bool isStarter = _initialStarters.Contains(sid);

            if (!isStarter && engagements < 10)
            {
                continue;
            }

            if (info.Team == winTeam)
            {
                // 【漏洞修復】：1v1 開局參賽者或已打滿 30 勝才離開的玩家，即使提前退服也照常完成結算
                bool allowOfflineWinner = (_liveMatchTargetPlayers == 2 && isStarter) || _postMatchDisconnected.Contains(sid);
                if (!isCurrentlyOnline && !allowOfflineWinner)
                {
                    continue;
                }

                winnersList.Add(new EloPlayerMatchStat
                {
                    SteamId = sid.ToString(),
                    Name = info.Name,
                    Kills = k,
                    Deaths = d,
                    Hs = hs,
                    Online = isCurrentlyOnline
                });
            }
            else
            {
                losersList.Add(new EloPlayerMatchStat
                {
                    SteamId = sid.ToString(),
                    Name = info.Name,
                    Kills = k,
                    Deaths = d,
                    Hs = hs,
                    Online = isCurrentlyOnline
                });
            }
        }

        if (winnersList.Count > maxPerTeam)
        {
            winnersList.Sort(static (a, b) =>
            {
                int cmp = b.Online.CompareTo(a.Online);
                if (cmp != 0) return cmp;
                cmp = (b.Kills + b.Deaths).CompareTo(a.Kills + a.Deaths);
                return cmp != 0 ? cmp : b.Kills.CompareTo(a.Kills);
            });
            winnersList.RemoveRange(maxPerTeam, winnersList.Count - maxPerTeam);
        }

        if (losersList.Count > maxPerTeam)
        {
            losersList.Sort(static (a, b) =>
            {
                int cmp = (b.Kills + b.Deaths).CompareTo(a.Kills + a.Deaths);
                return cmp != 0 ? cmp : b.Deaths.CompareTo(a.Deaths);
            });
            losersList.RemoveRange(maxPerTeam, losersList.Count - maxPerTeam);
        }

        if (winnersList.Count == 0 || losersList.Count == 0) return;

        if (_liveMatchTargetPlayers == 4 && (winnersList.Count < 1 || losersList.Count < 1))
        {
            return;
        }

        int totalWinnerKills = 0;
        for (int i = 0; i < winnersList.Count; i++) totalWinnerKills += winnersList[i].Kills;

        int totalLoserKills = 0;
        for (int i = 0; i < losersList.Count; i++) totalLoserKills += losersList[i].Kills;

        bool is2v2Mode = _liveMatchTargetPlayers == 4;
        int targetScore = Config.MatchSettings.FinalMatchWinScore;
        int minAbsoluteLoserKills = is2v2Mode ? (targetScore >= 20 ? 3 : 2) : (targetScore >= 20 ? 2 : 1);
        int minWinnerKills = Math.Max(3, winnerScore / 2);

        if (totalLoserKills < minAbsoluteLoserKills ||
            (totalLoserKills < 3 && loserScore <= 1) ||
            (is2v2Mode && totalLoserKills < 5 && loserScore <= 2) ||
            totalWinnerKills < minWinnerKills)
        {
            Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Orange}偵 測 到 本 場 無 效 數 據，本 場 不 計 入 排 位 積 分");
            return;
        }

        _hasSubmittedElo = true;

        for (int i = 0; i < winnersList.Count; i++)
        {
            if (ulong.TryParse(winnersList[i].SteamId.AsSpan(), out ulong id)) _rankMemoryCache.TryRemove(id, out _);
        }
        for (int i = 0; i < losersList.Count; i++)
        {
            if (ulong.TryParse(losersList[i].SteamId.AsSpan(), out ulong id)) _rankMemoryCache.TryRemove(id, out _);
        }
        _topMemoryCache = null;

        var firstWinner = winnersList[0];
        var firstLoser = losersList[0];

        var payload = new EloReportPayload
        {
            ApiKey        = Config.EloSettings.StatsApiKey,
            MatchId       = Guid.NewGuid().ToString("N"),
            MapName       = Server.MapName ?? "Unknown",
            Mode          = _liveMatchTargetPlayers == 4 ? "2v2" : "1v1",
            TargetScore   = Config.MatchSettings.FinalMatchWinScore,
            WinnerScore   = winnerScore,
            LoserScore    = loserScore,
            WinnerSteamId = firstWinner.SteamId,
            WinnerName    = firstWinner.Name,
            WinnerKills   = firstWinner.Kills,
            WinnerHs      = firstWinner.Hs,
            LoserSteamId  = firstLoser.SteamId,
            LoserName     = firstLoser.Name,
            LoserKills    = firstLoser.Kills,
            LoserHs       = firstLoser.Hs,
            Winners       = winnersList,
            Losers        = losersList
        };

        string apiUrl = Config.EloSettings.StatsApiUrl;
        _ = Task.Run(() => SendEloReportAsync(apiUrl, payload));
    }

    private void PrintPlayerRankToPrivateChat(CCSPlayerController player, string playerName, EloQueryResponse result)
    {
        if (!result.Found)
        {
            player.PrintToChat($" {_cachedPrefix} {ChatColors.Gold}{playerName} {ChatColors.White} | 目前段位：{ChatColors.LightBlue}{result.RankTitle} {ChatColors.White} | 初始積分：{ChatColors.Lime}900");
            player.PrintToChat($" {_cachedPrefix} {ChatColors.White}戰績狀態：{ChatColors.Grey}尚未完成 30 回合排位定級賽");
            player.PrintToCenter($"段位：尚未定級 ( 30 回合定級賽中 )");
        }
        else
        {
            player.PrintToChat($" {_cachedPrefix} {ChatColors.Gold}{playerName} {ChatColors.White} | 排名：{ChatColors.Lime}第 {result.RankPos} 名 {ChatColors.White} | 段位：{ChatColors.Gold}{result.RankTitle}");
            player.PrintToChat($" {_cachedPrefix} {ChatColors.White}積分：{ChatColors.Green}{result.Elo} {ChatColors.White} | 戰績：{ChatColors.Lime}{result.Wins} 勝 {ChatColors.DarkRed} {result.Losses} 敗 {ChatColors.Orange}{result.WinRate} % {ChatColors.White} | 爆頭：{ChatColors.Orange}{result.HsRate} %");
            player.PrintToCenter($"你 的 段 位：{result.RankTitle} | 積 分：{result.Elo} 分");
        }
    }

    // 【純私訊模式】：僅回傳私訊與中央文字，不修改 TAB 積分亦不觸發全服揭露封包
    private void TriggerPlayerRankQuery(CCSPlayerController player)
    {
        if (!Config.EloSettings.EloSystemEnabled || string.IsNullOrWhiteSpace(Config.EloSettings.StatsApiUrl) || player.SteamID == 0)
            return;

        ulong sId = player.SteamID;
        float now = Server.CurrentTime;

        if (_rankQueryCooldown.TryGetValue(sId, out float nextAllowedTime))
        {
            float diff = nextAllowedTime - now;
            if (diff > 0f && diff <= RankQueryCooldownSeconds)
            {
                int remainingSeconds = (int)Math.Ceiling(diff);
                player.PrintToChat($" {_cachedPrefix} {ChatColors.Orange}查詢冷卻中，請於 {ChatColors.Lime}{remainingSeconds} 秒{ChatColors.Orange} 後再試");
                return;
            }
        }

        _rankQueryCooldown[sId] = now + RankQueryCooldownSeconds;
        string pName = player.PlayerName ?? "Player";

        if (_rankMemoryCache.TryGetValue(sId, out var cached) && Environment.TickCount64 < cached.ExpireTick)
        {
            PrintPlayerRankToPrivateChat(player, pName, cached.Data);
            return;
        }

        string apiUrl = Config.EloSettings.StatsApiUrl;
        _ = Task.Run(() => QueryPlayerRankAsync(sId, pName, apiUrl));
    }

    private void PrintTopPlayersToPrivateChat(CCSPlayerController player, List<EloTopPlayerItem>? topPlayers)
    {
        if (topPlayers == null || topPlayers.Count == 0)
        {
            player.PrintToChat($" {_cachedPrefix} {ChatColors.Grey}目前尚無排位完賽紀錄");
            return;
        }

        for (int i = 0; i < topPlayers.Count; i++)
        {
            var item = topPlayers[i];
            player.PrintToChat($" {_cachedPrefix} {ChatColors.Gold}{item.Name} {ChatColors.White}| 排名：{ChatColors.Lime}第 {item.RankPos} 名 {ChatColors.White}| 段位：{ChatColors.Gold}{item.RankTitle}{ChatColors.White} | 積分：{ChatColors.Green}{item.Elo}");
        }
    }

    private void TriggerTopRankQuery(CCSPlayerController player)
    {
        if (!Config.EloSettings.EloSystemEnabled || string.IsNullOrWhiteSpace(Config.EloSettings.StatsApiUrl) || player.SteamID == 0)
            return;

        ulong sId = player.SteamID;
        float now = Server.CurrentTime;

        if (_topQueryCooldown.TryGetValue(sId, out float nextAllowedTime))
        {
            float diff = nextAllowedTime - now;
            if (diff > 0f && diff <= RankQueryCooldownSeconds)
            {
                int remainingSeconds = (int)Math.Ceiling(diff);
                player.PrintToChat($" {_cachedPrefix} {ChatColors.Orange}查詢冷卻中，請於 {ChatColors.Lime}{remainingSeconds} 秒{ChatColors.Orange} 後再試");
                return;
            }
        }

        _topQueryCooldown[sId] = now + RankQueryCooldownSeconds;

        var cachedTop = _topMemoryCache;
        if (cachedTop != null && Environment.TickCount64 < cachedTop.ExpireTick)
        {
            PrintTopPlayersToPrivateChat(player, cachedTop.Items);
            return;
        }

        string apiUrl = Config.EloSettings.StatsApiUrl;
        _ = Task.Run(() => QueryTopRankAsync(sId, apiUrl));
    }

    private Task<List<EloTopPlayerItem>?> GetOrStartTopQueryAsync(string apiUrl)
    {
        lock (_topFetchLock)
        {
            if (_inflightTopTask == null || _inflightTopTask.IsCompleted)
            {
                _inflightTopTask = FetchTopRankFromApiAsync(apiUrl);
            }
            return _inflightTopTask;
        }
    }

    private async Task<List<EloTopPlayerItem>?> FetchTopRankFromApiAsync(string apiUrl)
    {
        const int maxRetries = 2;
        try
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    if (!Config.EloSettings.EloSystemEnabled) return null;

                    string url = $"{apiUrl}?action=top";
                    var result = await FetchJsonZeroGcAsync(url, EloJsonContext.Default.EloTopResponse).ConfigureAwait(false);
                    if (result is { Success: true })
                    {
                        var list = result.TopPlayers ?? [];
                        _topMemoryCache = new TopCacheEntry(list, Environment.TickCount64 + TopCacheTtlMs);
                        return list;
                    }

                    if (attempt < maxRetries)
                    {
                        await Task.Delay(500).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(500).ConfigureAwait(false);
                    }
                    else
                    {
                        Console.WriteLine($"[LiteMatchManager] Top Query Error: {ex.Message}");
                    }
                }
            }
            return null;
        }
        finally
        {
            lock (_topFetchLock)
            {
                _inflightTopTask = null;
            }
        }
    }

    private async Task QueryTopRankAsync(ulong steamId, string apiUrl)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        var topPlayers = await GetOrStartTopQueryAsync(apiUrl).ConfigureAwait(false);
        if (topPlayers == null || !Config.EloSettings.EloSystemEnabled)
        {
            Server.NextFrame(() => _topQueryCooldown.Remove(steamId));
            return;
        }

        Server.NextFrame(() =>
        {
            if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;

            ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p is { IsValid: true, Handle: not 0, SteamID: var sid } && sid == steamId)
                {
                    PrintTopPlayersToPrivateChat(p, topPlayers);
                    break;
                }
            }
        });
    }

    private async Task SendEloReportAsync(string apiUrl, EloReportPayload payload)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        const int maxRetries = 3;
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload, EloJsonContext.Default.EloReportPayload);

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                if (!Config.EloSettings.EloSystemEnabled) return;

                var (ok, statusCode, result) = await PostJsonZeroGcAsync(apiUrl, jsonBytes, EloJsonContext.Default.EloReportResponse).ConfigureAwait(false);
                if (!ok)
                {
                    Console.WriteLine($"[LiteMatchManager] Elo API HTTP Status Error ({(int)statusCode}), Attempt {attempt}/{maxRetries}");
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(1000).ConfigureAwait(false);
                        continue;
                    }
                    return;
                }

                if (!Config.EloSettings.EloSystemEnabled) return;
                if (result is not { Success: true })
                {
                    if (result is { Duplicate: true }) return;

                    string rejectMsg = result?.Message ?? "";
                    bool isInvalidDataReject =
                        rejectMsg.Contains("Anti-boost", StringComparison.OrdinalIgnoreCase) ||
                        rejectMsg.Contains("valid criteria", StringComparison.OrdinalIgnoreCase);

                    Server.NextFrame(() =>
                    {
                        if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;
                        if (isInvalidDataReject)
                        {
                            Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Orange}偵 測 到 本 場 無 效 數 據，本 場 不 計 入 排 位 積 分");
                        }
                        else
                        {
                            Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Orange}排 位 積 分 結 算 異 常，本 場 暫 未 計 入 積 分");
                        }
                    });
                    return;
                }

                if (result.Winners is { Count: > 0 } && result.Losers is { Count: > 0 })
                {
                    Server.NextFrame(() =>
                    {
                        if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;

                        bool shouldReveal = false;
                        for (int i = 0; i < result.Winners.Count; i++)
                        {
                            var w = result.Winners[i];
                            Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Gold}👑 勝方：{ChatColors.Lime}{w.Name} {ChatColors.Gold}{w.Rank} {ChatColors.White}積分：{ChatColors.Green}{w.NewElo} + {w.Delta} ▲ {ChatColors.Grey}| 爆頭率 {w.HsRate}%");
                            if (ulong.TryParse(w.SteamId.AsSpan(), out ulong sid) && UpdateOnlinePlayerEloCache(sid, w.NewElo, revealImmediately: false))
                            {
                                shouldReveal = true;
                            }
                        }
                        for (int i = 0; i < result.Losers.Count; i++)
                        {
                            var l = result.Losers[i];
                            Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Grey}💀 敗方：{ChatColors.White}{l.Name} {ChatColors.LightBlue}{l.Rank} {ChatColors.White}積分：{ChatColors.Red}{l.NewElo} - {l.Delta} ▼ {ChatColors.Grey}| 爆頭率 {l.HsRate}%");
                            if (ulong.TryParse(l.SteamId.AsSpan(), out ulong sid) && UpdateOnlinePlayerEloCache(sid, l.NewElo, revealImmediately: false))
                            {
                                shouldReveal = true;
                            }
                        }

                        if (shouldReveal)
                        {
                            RevealScoreboardRanksOnce();
                        }
                    });
                }
                else
                {
                    ulong.TryParse(payload.WinnerSteamId.AsSpan(), out ulong wSteamId);
                    ulong.TryParse(payload.LoserSteamId.AsSpan(), out ulong lSteamId);

                    Server.NextFrame(() =>
                    {
                        if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;
                        Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Gold}👑 勝方：{ChatColors.Lime}{payload.WinnerName} {ChatColors.Gold}{result.WinnerRank} {ChatColors.White}積分：{ChatColors.Green}{result.WinnerNewElo} + {result.WinnerDelta} ▲ {ChatColors.Grey}| 爆頭率 {result.WinnerHsRate}%");
                        Server.PrintToChatAll($" {_cachedPrefix} {ChatColors.Grey}💀 敗方：{ChatColors.White}{payload.LoserName} {ChatColors.Gold}{result.LoserRank} {ChatColors.White}積分：{ChatColors.Red}{result.LoserNewElo} - {result.LoserDelta} ▼ {ChatColors.Grey}| 爆頭率 {result.LoserHsRate}%");

                        bool shouldReveal = false;
                        if (wSteamId > 0 && UpdateOnlinePlayerEloCache(wSteamId, result.WinnerNewElo, revealImmediately: false)) shouldReveal = true;
                        if (lSteamId > 0 && UpdateOnlinePlayerEloCache(lSteamId, result.LoserNewElo, revealImmediately: false)) shouldReveal = true;
                        if (shouldReveal)
                        {
                            RevealScoreboardRanksOnce();
                        }
                    });
                }
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LiteMatchManager] Elo API Error (Attempt {attempt}/{maxRetries}): {ex.Message}");
                if (attempt < maxRetries)
                {
                    await Task.Delay(1000).ConfigureAwait(false);
                }
            }
        }
    }

    // 【純私訊模式】：僅更新查詢快取並私訊本人，不修改 TAB 積分快取亦不觸發計分板揭露
    private async Task QueryPlayerRankAsync(ulong steamId, string playerName, string apiUrl)
    {
        if (!Config.EloSettings.EloSystemEnabled) return;

        var result = await GetOrStartRankQueryAsync(steamId, apiUrl, maxRetries: 2, logError: true).ConfigureAwait(false);
        if (result is not { Success: true } || !Config.EloSettings.EloSystemEnabled)
        {
            Server.NextFrame(() => _rankQueryCooldown.Remove(steamId));
            return;
        }

        Server.NextFrame(() =>
        {
            if (_isServerShuttingDown || !Config.EloSettings.EloSystemEnabled) return;

            ReadOnlySpan<CCSPlayerController> players = CollectionsMarshal.AsSpan(_serverPlayersCache);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p is { IsValid: true, Handle: not 0, SteamID: var sid } && sid == steamId)
                {
                    PrintPlayerRankToPrivateChat(p, playerName, result);
                    break;
                }
            }
        });
    }
}
