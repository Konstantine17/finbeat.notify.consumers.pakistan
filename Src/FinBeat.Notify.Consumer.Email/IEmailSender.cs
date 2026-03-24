namespace FinBeat.Notify.Consumer.TeamsEmail;

public interface IEmailSender
{
    Task SendAsync(string from, string to, string subject, string body, Dictionary<string, string> attachments = null, CancellationToken cancellationToken = default);
}
