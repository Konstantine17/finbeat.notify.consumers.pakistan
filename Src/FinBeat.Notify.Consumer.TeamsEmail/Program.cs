using FinBeat.Notify.Consumer.Common.DependencyInjections;
using FinBeat.Notify.Consumer.TeamsEmail;
using FinBeat.Notify.Events;
using JasperFx;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTemplateService();

builder.Services.AddTeamsWebhookSender(builder.Configuration);


builder.ConfigureWolverine(opts =>
{
    opts.ListenToBrokerQueue(EventTopics.TeamsEmailMessageTopic);
}, PresentationLayer.Assembly);

builder.ConfigureLoggingAndTracing(PresentationLayer.Name);

var host = builder.Build();

await host.RunJasperFxCommands(args);
