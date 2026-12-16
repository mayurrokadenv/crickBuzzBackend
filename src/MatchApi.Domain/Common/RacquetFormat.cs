namespace MatchApi.Domain.Common;

public static class RacquetFormat
{
    public static string? Validate(string? format) => format switch
    {
        null => null,
        "Single" or "Double" or "Mixed Double" => format,
        _ => throw new InvalidOperationException("Format must be Single, Double, or Mixed Double.")
    };
}
