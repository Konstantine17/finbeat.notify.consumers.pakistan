using FinBeat.Notify.Consumer.Common.DependencyInjections;
using FinBeat.Notify.Events;
using FinBeat.Notify.Consumer.TeamsEmail;
using JasperFx;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpClient();

builder.Services.AddTemplateService();
//builder.Services.AddGraphEmailSender(builder.Configuration);
builder.Services.AddInfoBipConfiguration(builder.Configuration);

builder.ConfigureWolverine(opts =>
{
    opts.ListenToBrokerQueue(EventTopics.EmailMessageTopic);
}, PresentationLayer.Assembly);

builder.ConfigureLoggingAndTracing(PresentationLayer.Name);

var host = builder.Build();

return await host.RunJasperFxCommands(args);
