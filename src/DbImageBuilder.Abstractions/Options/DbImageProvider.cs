namespace DbImageBuilder.Abstractions.Options;
/// <summary>
/// Utility enumeration that is used to reflect what database provider that we want to create the
/// image for. In the current use case, this is restricted to either a Postgres provider, or an
/// Oracle provider.
/// </summary>
public enum DbImageProvider
{
    Postgres,
    Oracle
}