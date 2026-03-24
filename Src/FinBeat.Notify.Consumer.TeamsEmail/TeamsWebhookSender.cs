using FinBeat.Notify.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace FinBeat.Notify.Consumer.TeamsEmail;

public sealed class TeamsWebhookSender : ITeamsWebhookSender
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsSnapshot<WebhookOptions> _options;
    private readonly ILogger<TeamsWebhookSender> _logger;

    public TeamsWebhookSender(
        IHttpClientFactory httpClientFactory,
        IOptionsSnapshot<WebhookOptions> options,
        ILogger<TeamsWebhookSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessageEvent evt, string renderedMessage, CancellationToken ct)
    {
        var opt = _options.Value;

        if (!opt.Enabled)
            throw new InvalidOperationException("TeamsWebhook disabled");

        if (string.IsNullOrWhiteSpace(opt.Url))
            throw new InvalidOperationException("TeamsWebhook:Url is empty");

        var title = BuildTitle(evt.Subject, opt.TitlePrefix);
        var markdown = BuildMarkdown(title, evt, renderedMessage);

        var payload = new { text = markdown };
        var json = JsonSerializer.Serialize(payload, JsonOpts);

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(Math.Max(1, opt.TimeoutSeconds));

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await client.PostAsync(opt.Url, content, ct);
        var respBody = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            _logger.LogWarning("Teams webhook non-success: {Code} {Reason}. Body: {Body}",
                (int)resp.StatusCode, resp.ReasonPhrase, respBody);

            throw new HttpRequestException($"Teams webhook failed: {(int)resp.StatusCode} {resp.ReasonPhrase}");
        }
    }

    private static string BuildTitle(string subject, string? prefix)
    {
        subject = subject?.Trim() ?? "";
        prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim();
        if (string.IsNullOrWhiteSpace(prefix)) return subject;
        if (string.IsNullOrWhiteSpace(subject)) return prefix;
        return $"{prefix} {subject}";
    }

    private static string BuildMarkdown(string title, EmailMessageEvent evt, string message)
    {
        var sb = new StringBuilder();
        sb.Append("**").Append(Escape(title)).AppendLine("**");
        sb.AppendLine();
        sb.AppendLine($"**To:** {Escape(evt.To)}");
        sb.AppendLine($"**From:** {Escape(evt.From)}");

        if (evt.Bcc is { Count: > 0 })
            sb.AppendLine($"**Bcc:** {Escape(string.Join(", ", evt.Bcc))}");

        sb.AppendLine();
        sb.AppendLine(message ?? string.Empty);

        if (evt.Attachments is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("**Attachments:**");
            foreach (var (fileName, _) in evt.Attachments)
                sb.AppendLine($"- {Escape(fileName)}");
        }

        return sb.ToString().Trim();
    }

    private static string Escape(string s)
        => (s ?? "").Replace("*", "\\*").Replace("_", "\\_").Replace("`", "\\`");
}
