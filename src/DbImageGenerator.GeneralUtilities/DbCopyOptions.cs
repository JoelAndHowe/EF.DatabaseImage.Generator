namespace DbImageGenerator.GeneralUtilities;

public sealed class DbCopyOptions
{
    public const string SectionName = "DbCopy";

    public string SourceConnectionString { get; set; } = string.Empty;
    public string TargetConnectionString { get; set; } = string.Empty;

    public int BatchSize { get; set; } = 200;
    public int ExistsCheckChunkSize { get; set; } = 900;
}
