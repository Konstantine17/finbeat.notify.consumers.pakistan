namespace FinBeat.Notify.Consumer.TeamsEmail;

public sealed class GraphEmailOptions
{
    public const string SectionName = "GraphEmail";

    public string TenantId { get; init; } = string.Empty;

    public string ClientId { get; init; } = string.Empty;

    public string ClientSecret { get; init; } = string.Empty;
}
