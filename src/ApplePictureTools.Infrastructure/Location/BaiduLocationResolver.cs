using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.Location;

public sealed class BaiduLocationResolver : ILocationResolver
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };
    private static readonly ConcurrentDictionary<string, string> AddressCache = new(StringComparer.OrdinalIgnoreCase);

    static BaiduLocationResolver()
    {
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ApplePictureTools/1.0 (local Windows photo editor)");
    }

    public async Task<string?> ResolveAddressAsync(
        double latitude,
        double longitude,
        BaiduMapOptions options,
        CancellationToken cancellationToken)
    {
        if (!options.EnableAddressLookup)
        {
            return null;
        }

        var publicCacheKey = GetCacheKey("nominatim", latitude, longitude);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return await ResolveWithCacheAsync(publicCacheKey, () => ResolveWithNominatimAsync(latitude, longitude, cancellationToken)).ConfigureAwait(false);
        }

        var baiduCacheKey = GetCacheKey("baidu", latitude, longitude);
        if (AddressCache.TryGetValue(baiduCacheKey, out var cachedBaiduAddress))
        {
            return cachedBaiduAddress;
        }

        var url = $"https://api.map.baidu.com/reverse_geocoding/v3/?ak={Uri.EscapeDataString(options.ApiKey)}&output=json&coordtype=wgs84ll&location={latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},{longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        var result = await HttpClient.GetFromJsonAsync<BaiduReverseGeocodeResponse>(url, cancellationToken).ConfigureAwait(false);
        if (result?.Status != 0)
        {
            return await ResolveWithCacheAsync(publicCacheKey, () => ResolveWithNominatimAsync(latitude, longitude, cancellationToken)).ConfigureAwait(false);
        }

        var address = string.IsNullOrWhiteSpace(result.Result?.FormattedAddress)
            ? result.Result?.SematicDescription
            : result.Result.FormattedAddress;
        if (!string.IsNullOrWhiteSpace(address))
        {
            AddressCache[baiduCacheKey] = address;
            return address;
        }

        return await ResolveWithCacheAsync(publicCacheKey, () => ResolveWithNominatimAsync(latitude, longitude, cancellationToken)).ConfigureAwait(false);
    }

    private static async Task<string?> ResolveWithCacheAsync(string cacheKey, Func<Task<string?>> resolveAsync)
    {
        if (AddressCache.TryGetValue(cacheKey, out var cachedAddress))
        {
            return cachedAddress;
        }

        var address = await resolveAsync().ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(address))
        {
            AddressCache[cacheKey] = address;
        }

        return address;
    }

    private static string GetCacheKey(string provider, double latitude, double longitude)
        => $"{provider}:{latitude:F6},{longitude:F6}";

    private static async Task<string?> ResolveWithNominatimAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        var url = $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&addressdetails=1&accept-language=zh-CN,zh;q=0.9,en;q=0.7&lat={latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}&lon={longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        var result = await HttpClient.GetFromJsonAsync<NominatimReverseGeocodeResponse>(url, cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(result?.DisplayName) ? null : result.DisplayName;
    }

    private sealed class BaiduReverseGeocodeResponse
    {
        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonPropertyName("result")]
        public BaiduReverseGeocodeResult? Result { get; set; }
    }

    private sealed class BaiduReverseGeocodeResult
    {
        [JsonPropertyName("formatted_address")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("sematic_description")]
        public string? SematicDescription { get; set; }
    }

    private sealed class NominatimReverseGeocodeResponse
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}