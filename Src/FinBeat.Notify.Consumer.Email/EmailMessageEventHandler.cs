using System.Diagnostics;
using FinBeat.Notify.Consumer.Common.Config;
using Infobip.Api.Client;
using Infobip.Api.Client.Api;
using Infobip.Api.Client.Client;
using Microsoft.Extensions.Options;
using Wolverine;

namespace FinBeat.Notify.Consumer.Email;

using Common.Services;
using Events;

public sealed class EmailMessageEventHandler(
    ILogger<EmailMessageEventHandler> logger,
    IHttpClientFactory httpClientFactory,
    ITemplateService templateService,
    IOptions<InfoBipOptions> options
)
{
    private static readonly ActivitySource ActivitySource = new("EmailMessageEventHandler");

    public async Task Handle(EmailMessageEvent messageEvent, IMessageContext context,
        CancellationToken cancellationToken = default)
    {
        using var activity = CreateActivity(ActivitySource, nameof(EmailMessageEventHandler), messageEvent,
            ActivityKind.Consumer);
        activity?.SetTag("messageId", messageEvent.Id.ToString());

        var message = messageEvent.Message;
        if (messageEvent.IsTemplate)
        {
            message = await templateService.RenderAsync(message, messageEvent.Variables);
        }

        logger.LogInformation("Handling EmailMessage: {EmailMessageSubject} to {EmailMessageTo}, Message: {Message}",
            messageEvent.Subject, messageEvent.To, message);

        var httpClient = httpClientFactory.CreateClient();
        var apiCfg = options.Value;
        var emailApi = new EmailApi(httpClient, apiCfg.ToConfiguration());

        List<FileParameter>? fileParameters = null;
        List<Stream>? streams = null;
        if (messageEvent.Attachments != null)
        {
            fileParameters = [];
            streams = [];
            foreach (var (fileName, value) in messageEvent.Attachments)
            {
                byte[] bytes;

                if (Guid.TryParse(value, out _))
                {
                    bytes = await httpClient.GetByteArrayAsync(
                        $"https://files-manager-pak-test.htz-k8s.2pp.dev/file/content/{value}",
                        cancellationToken
                    );
                }
                else
                {
                    bytes = Convert.FromBase64String(value);
                }

                var stream = new MemoryStream(bytes);
                streams.Add(stream);

                fileParameters.Add(new FileParameter(fileName, "application/octet-stream", stream));
            }

        }

        try
        {
            logger.LogInformation("Handling EmailMessage: {EmailMessageSubject} to {EmailMessageTo}, Message: {Message}, NotifyUrl: {NotifyUrl}",
                messageEvent.Subject, messageEvent.To, message, apiCfg.CallbackUrl.Replace("sms", "email"));

            var messageResp = await emailApi.SendEmailAsync(
                from: messageEvent.From,
                to: [messageEvent.To],
                subject: messageEvent.Subject,
                text: message,
                attachment: fileParameters,
                messageId: messageEvent.Id.ToString(),
                cancellationToken: cancellationToken,
                notifyUrl: apiCfg.CallbackUrl.Replace("sms","email")
            );

            if (messageResp == null)
            {
                await context.RespondToSenderAsync(new NotifyStatusEvent(
                        messageEvent.Id,
                        NotifyStatus.Failed,
                        ErrorMessage: "No response from Email API"
                    )
                );
                return;
            }

            await context.RespondToSenderAsync(new NotifyStatusEvent(
                messageEvent.Id,
                NotifyStatus.Sent
            ));

            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (ApiException e)
        {
            activity?.SetStatus(ActivityStatusCode.Error, $"Email API exception: {e.Message}");
            await context.RespondToSenderAsync(new NotifyStatusEvent(
                    messageEvent.Id,
                    NotifyStatus.Failed,
                    ErrorMessage: e.Message
                )
            );
        }
        finally
        {
            streams?.ForEach(s => s.Dispose());
        }

    }

    public static Activity? CreateActivity(ActivitySource activitySource, string name, IMessageEventBase messageEvent,
        ActivityKind kind)
    {
        if (messageEvent.Activity != null)
        {
            return activitySource.CreateActivity(name, kind, messageEvent.Activity.Value);
        }

        return activitySource.CreateActivity(name, kind);
    }
}
