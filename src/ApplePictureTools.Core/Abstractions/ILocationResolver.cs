using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface ILocationResolver
{
    Task<string?> ResolveAddressAsync(double latitude, double longitude, BaiduMapOptions options, CancellationToken cancellationToken);
}