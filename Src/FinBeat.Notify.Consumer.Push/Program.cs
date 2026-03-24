using FinBeat.Notify.Consumer.Common.DependencyInjections;
using FinBeat.Notify.Events;
using FinBeat.Notify.Consumer.Push;
using JasperFx;
using FinBeat.Notify.Consumer.Push.DependencyInjections;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTemplateService();
builder.Services.AddFirebaseMessaging(builder.Configuration);

builder.ConfigureWolverine(opts =>
{
    opts.ListenToBrokerQueue(EventTopics.PushMessageTopic);
}, PresentationLayer.Assembly);

builder.ConfigureLoggingAndTracing(PresentationLayer.Name);

var host = builder.Build();

return await host.RunJasperFxCommands(args);
