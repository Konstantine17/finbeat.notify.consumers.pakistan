using System.Diagnostics;
using System.Text.Json;
using Infobip.Api.Client.Model;
using Microsoft.AspNetCore.Mvc;

namespace FinBeat.Notify.Consumer.WebApi.Endpoints.SmsReports;

using Events;

internal static class SmsReportsEndpoint
{
    private static readonly ActivitySource ActivitySource = new("SmsReportsEndpoint");
    public static IEndpointRouteBuilder MapSmsReportsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/sms/reports", SmsReportHandler);
        return endpoints;
    }

    private static async Task SmsReportHandler(
        [FromBody] SmsDeliveryResult result,
        [FromServices] IMessageBus messageBus
    )
    {
        foreach (var report in result.Results)
        {
            using var activity = CreateActivity(ActivitySource, nameof(SmsReportHandler), report.CallbackData,
                ActivityKind.Consumer);
            var messageId = report.MessageId;
            var status = report.Status;
            var internalStatus = status.GroupName switch
            {
                MessageGeneralStatus.Delivered => NotifyStatus.Delivered,
                MessageGeneralStatus.Pending => NotifyStatus.Pending,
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
        if (cbData != null) activity = JsonSerializer.Deserialize<ActivityContext>(cbData);
        if (activity != null)
        {
            return activitySource.CreateActivity(name, kind, activity.Value);
        }

        return activitySource.CreateActivity(name, kind);
    }
}