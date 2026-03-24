namespace FinBeat.Notify.Consumer.TeamsEmail;

public sealed class WebhookOptions
{
    public bool Enabled { get; set; } = true;

    public string Url { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 10;

    public string? TitlePrefix { get; set; } = "[TECH]";
}
