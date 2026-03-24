using System.Diagnostics;
using FinBeat.Notify.Consumer.Common.Config;
using Infobip.Api.Client;
using Infobip.Api.Client.Api;
using Infobip.Api.Client.Model;
using Microsoft.Extensions.Options;
using Wolverine;

namespace FinBeat.Notify.Consumer.Sms;

using Common.Services;
using Events;

public class SmsMessageEventHandler(
    ILogger<SmsMessageEventHandler> logger,
    IHttpClientFactory httpClientFactory,
    ITemplateService templateService,
    IOptionsSnapshot<InfoBipOptions> options
)
{
    private static readonly ActivitySource ActivitySource = new("SmsMessageEventHandler");
    public async Task Handle(SmsMessageEvent messageEvent, IMessageContext context,
        CancellationToken cancellationToken = default)
    {
        var message = messageEvent.Message;
        if (messageEvent.IsTemplate)
        {
            message = await templateService.RenderAsync(message, messageEvent.Variables);
        }

        using var activity = CreateActivity(ActivitySource, nameof(SmsMessageEventHandler), messageEvent,
            ActivityKind.Consumer);

        activity?.SetTag("messageId", messageEvent.Id.ToString());

        logger.LogInformation("Handling SmsMessage to {SmsMessageTo}, Message: {Message}", messageEvent.To, message);
        var httpClient = httpClientFactory.CreateClient();
        var apiCfg = options.Value;
        var smsMessage = new SmsMessage(
            sender: messageEvent.From ?? apiCfg.DefaultSender,
            destinations: [new SmsDestination(messageEvent.To, messageEvent.Id.ToString())],
            content: new SmsMessageContent(new SmsTextContent(message)),
            webhooks: new SmsWebhooks(new SmsMessageDeliveryReporting(apiCfg.CallbackUrl, notify: true), "application/json")
        );

        var smsReq = new SmsRequest(messages: [smsMessage]);

        logger.LogInformation("SMSRequest {SmsMessageTo}", smsReq.ToJson());

        var smsApi = new SmsApi(httpClient, apiCfg.ToConfiguration());
        try
        {
            var smsResp = await smsApi.SendSmsMessagesAsync(smsReq, cancellationToken);
            var messageResp = smsResp?.Messages.FirstOrDefault();
            if (messageResp == null)
            {
                await context.RespondToSenderAsync(new NotifyStatusEvent(
                        messageEvent.Id,
                        NotifyStatus.Failed,
                        ErrorMessage: "No response from SMS API"
                    )
                );
                return;
            }

            switch (messageResp.Status.GroupName)
            {
                case MessageGeneralStatus.Pending:
                    activity?.SetStatus(ActivityStatusCode.Ok);
                    await context.RespondToSenderAsync(new NotifyStatusEvent(
                            messageEvent.Id,
                            NotifyStatus.Sent
                        )
                    );
                    break;
                case MessageGeneralStatus.Delivered:
                    activity?.SetStatus(ActivityStatusCode.Ok);
                    await context.RespondToSenderAsync(new NotifyStatusEvent(
                            messageEvent.Id,
                            NotifyStatus.Delivered
                        )
                    );
                    break;
                default:
                    activity?.SetStatus(
                        ActivityStatusCode.Error,
                        $"SMS sending failed with status: {messageResp.Status.Name} - {messageResp.Status.Description}"
                    );
                    await context.RespondToSenderAsync(new NotifyStatusEvent(
                            messageEvent.Id,
                            NotifyStatus.Failed,
                            ErrorMessage:
                            $"SMS sending failed with status: {messageResp.Status.Name} - {messageResp.Status.Description}"
                        )
                    );
                    break;
            }
        }
        catch (ApiException e)
        {
            activity?.SetStatus(ActivityStatusCode.Error, $"SMS API exception: {e.Message}");
            await context.RespondToSenderAsync(new NotifyStatusEvent(
                    messageEvent.Id,
                    NotifyStatus.Failed,
                    ErrorMessage: e.Message
                )
            );
        }
    }

    public static Activity? CreateActivity(ActivitySource activitySource, string name,
        IMessageEventBase messageEvent, ActivityKind kind)
    {
        if (messageEvent.Activity != null)
        {
            return activitySource.CreateActivity(name, kind, messageEvent.Activity.Value);
        }

        return activitySource.CreateActivity(name, kind);
    }
}