using Portfolio.Domain.Enums;

namespace Portfolio.Application.Services;

internal static class AssetTypeParser
{
    public static AssetType? TryParse(string? rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType))
            return null;

        if (AssetType.TryFromValue(rawType, out var byValue))
            return byValue;

        if (AssetType.TryFromName(rawType, ignoreCase: true, out var byName))
            return byName;

        return null;
    }

    public static AssetType ParseOrDefault(string? rawType, AssetType fallback) =>
        TryParse(rawType) ?? fallback;
}
