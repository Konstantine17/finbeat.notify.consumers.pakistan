using FinBeat.Notify.Consumer.Common.DependencyInjections;
using FinBeat.Notify.Events;
using FinBeat.Notify.Consumer.Sms;
using JasperFx;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpClient();

builder.Services.AddInfoBipConfiguration(builder.Configuration);

builder.Services.AddTemplateService();

builder.ConfigureWolverine(opts =>
{
    opts.ListenToBrokerQueue(EventTopics.SmsMessageTopic);
}, PresentationLayer.Assembly);

builder.ConfigureLoggingAndTracing(PresentationLayer.Name);

var host = builder.Build();

return await host.RunJasperFxCommands(args);
