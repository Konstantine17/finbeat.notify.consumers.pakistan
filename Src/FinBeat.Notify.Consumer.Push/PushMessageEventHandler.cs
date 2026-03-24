using FirebaseAdmin.Messaging;
using System.Diagnostics;
using Wolverine;

namespace FinBeat.Notify.Consumer.Push;

using Common.Services;
using Confluent.Kafka;
using Events;

public class PushMessageEventHandler(
    ILogger<PushMessageEventHandler> logger,
    ITemplateService templateService,
    FirebaseMessaging messaging)
{
    private static readonly ActivitySource ActivitySource = new("PushMessageEventHandler");
    public async Task Handle(PushMessageEvent messageEvent, IMessageContext context,
        CancellationToken cancellationToken = default)
    {
        using var activity = CreateActivity(ActivitySource, nameof(PushMessageEventHandler), messageEvent, ActivityKind.Consumer);

        var messageBody = messageEvent.Message;
        if (messageEvent.IsTemplate)
        {
            messageBody = await templateService.RenderAsync(messageBody, messageEvent.Variables);
        }

        await context.RespondToSenderAsync(new NotifyStatusEvent(messageEvent.Id, NotifyStatus.Pending, ErrorMessage: null));

        try
        {
            var firebaseMessage = new Message
            {
                Token = messageEvent.To,
                Notification = new Notification
                {
                    Title = ResolveTitle(messageEvent),
                    Body = messageBody
                }
            };

            var response = await messaging.SendAsync(firebaseMessage, cancellationToken);

            logger.LogInformation(
                "Sent push message {PushMessageId} to {PushMessageTo} with Firebase message id {FirebaseMessageId}",
                messageEvent.Id,
                messageEvent.To,
                response);

            await context.RespondToSenderAsync(new NotifyStatusEvent(messageEvent.Id, NotifyStatus.Sent, ErrorMessage: null));
            await context.RespondToSenderAsync(new NotifyStatusEvent(messageEvent.Id, NotifyStatus.Delivered, ErrorMessage: null));
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send push message {PushMessageId} to {PushMessageTo}", messageEvent.Id, messageEvent.To);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }

    public static Activity? CreateActivity(ActivitySource activitySource, string name, IMessageEventBase messageEvent, ActivityKind kind)
    {
        if (messageEvent.Activity != null)
        {
            return activitySource.CreateActivity(name, kind, messageEvent.Activity.Value);
        }

        return activitySource.CreateActivity(name, kind);
    }

    private static string? ResolveTitle(PushMessageEvent messageEvent)
    {
        return messageEvent.GetType().GetProperty("Title")?.GetValue(messageEvent) as string
            ?? messageEvent.GetType().GetProperty("Subject")?.GetValue(messageEvent) as string;
    }
}
