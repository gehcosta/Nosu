namespace Nosu.Tools.Mcp.Configuration;

public sealed class QuerynOptions
{
    public const string SectionName = "Queryn";

    public int DefaultMaxRows { get; set; } = 100;

    public int MaxAllowedRows { get; set; } = 1000;

    public int CommandTimeoutSeconds { get; set; } = 30;

    public int ConfirmationTtlMinutes { get; set; } = 5;
}
