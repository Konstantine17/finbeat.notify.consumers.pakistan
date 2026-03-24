using System.Diagnostics;
using System.Text.Json;
using Infobip.Api.Client.Model;
using Microsoft.AspNetCore.Mvc;

namespace FinBeat.Notify.Consumer.WebApi.Endpoints.EmailReports;

using Events;

public static class EmailReportsEndpoint
{
    private static readonly ActivitySource ActivitySource = new("EmailReportsEndpoint");
    public static IEndpointRouteBuilder MapEmailReportsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/email/reports", EmailReportHandler);
        return endpoints;
    }

    private static async Task EmailReportHandler(
        [FromBody] EmailWebhookDLRReportResponse result,
        [FromServices] IMessageBus messageBus
    )
    {
        foreach (var report in result.Results)
        {
            using var activity = CreateActivity(ActivitySource, nameof(EmailReportHandler), report.CallbackData,
                ActivityKind.Consumer);
            var messageId = report.MessageId;
            var status = report.Status;
            var internalStatus = status.GroupName switch
            {
                "DELIVERED" => NotifyStatus.Delivered,
                "PENDING" => NotifyStatus.Pending,
                _ => NotifyStatus.Failed
            };
            activity?.SetTag("messageId", messageId);
            activity?.SetStatus(
                internalStatus == NotifyStatus.Failed ? ActivityStatusCode.Error : ActivityStatusCode.Ok,
                internalStatus == NotifyStatus.Failed ? $"{status.Name}: {status.Description}" : null
            );
            await messageBus.PublishAsync(new NotifyStatusEvent(
                Id: Guid.Parse(messageId),
                Status: internalStatus,
                ErrorMessage: internalStatus == NotifyStatus.Failed ? $"{status.Name}: {status.Description}" : null
            ));
        }
    }

    public static Activity? CreateActivity(ActivitySource activitySource, string name,
        string? cbData, ActivityKind kind)
    {
        ActivityContext? activity = null;
        if (!string.IsNullOrWhiteSpace(cbData)) activity = JsonSerializer.Deserialize<ActivityContext>(cbData);
        if (activity != null)
        {
            return activitySource.CreateActivity(name, kind, activity.Value);
        }

        return activitySource.CreateActivity(name, kind);
    }
}
