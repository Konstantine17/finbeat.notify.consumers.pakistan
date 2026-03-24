using System.Reflection;
using JasperFx.CodeGeneration;
using JasperFx.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Utilities.Kafka.ConnectionStringParser;
using Utilities.Text.Json;
using Wolverine;
using Wolverine.Kafka;
using Wolverine.RabbitMQ;
using Wolverine.Runtime.Batching;

namespace FinBeat.Notify.Consumer.Common.DependencyInjections;

using Events;

public class MessageBrokerOptions
{
    internal Dictionary<string, Type> Messages { get; set; } = [];
    internal HashSet<string> ListenTopics { get; set; } = [];
    internal Dictionary<Type, Action<BatchingOptions>?> BatchConfigurations { get; set; } = [];

    public void ListenToBrokerQueue(string topic) => ListenTopics.Add(topic);

    public void PublishMessage<TMessageType>(string topic) 
        => Messages.Add(topic, typeof(TMessageType));
    
    public void BatchMessagesOf<TMessageType>(Action<BatchingOptions>? configure = null)
        => BatchConfigurations[typeof(TMessageType)] = configure;
    
    public void BatchMessagesOf(Type messageType, Action<BatchingOptions>? configure = null)
        => BatchConfigurations[messageType] = configure;
}

public static class ConsumerPresentationDependencyInjections
{
    private const string KafkaConnectionString = "KafkaMessaging";
    private const string RabbitMqConnectionString = "RabbitMqMessaging";
    /// <summary>
    /// Adds Wolverine with Kafka support to the host application builder.
    /// </summary>
    /// <param name="builder">The host application builder</param>
    /// <param name="configureTopics"> A delegate to configure the topics for Wolverine</param>
    /// <param name="appAssembly">The main application assembly</param>
    /// <returns></returns>
    public static IHostApplicationBuilder ConfigureWolverine(
        this IHostApplicationBuilder builder,
        Action<MessageBrokerOptions> configuration, Assembly appAssembly)
    {
        builder.UseWolverine(opts =>
        {
            opts.ApplicationAssembly = appAssembly;
            var isKafka = false;
            if (!string.IsNullOrEmpty(builder.Configuration.GetConnectionString(KafkaConnectionString)))
            {
                isKafka = true;
                opts.UseAndConfigureKafka(builder.Configuration.GetConnectionString(KafkaConnectionString)!);
                opts.PublishMessage<NotifyStatusEvent>().ToKafkaTopic(EventTopics.StatusResultTopic);
            }
            else if (!string.IsNullOrEmpty(builder.Configuration.GetConnectionString(RabbitMqConnectionString)))
            {
                opts.UseRabbitMq(builder.Configuration.GetConnectionString(RabbitMqConnectionString)!)
                    .AutoProvision();
                opts.PublishMessage<NotifyStatusEvent>().ToRabbitQueue(EventTopics.StatusResultTopic);
            }
            else
            {
#if !WOLVERINE_CODEGEN
                throw new InvalidOperationException("No messaging connection string configured for Kafka or RabbitMQ.");
#endif
            }

            // For development environments use dynamic type loading, since it allows to skip explicit code generation step.
            if (builder.Environment.IsDevelopment())
                opts.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;
            else
                opts.CodeGeneration.TypeLoadMode = TypeLoadMode.Static;

            var options = new MessageBrokerOptions();
            configuration(options);

            foreach (var optionsListenTopic in options.ListenTopics)
            {
                if (isKafka)
                    opts.ListenToKafkaTopic(optionsListenTopic);
                else
                    opts.ListenToRabbitQueue(optionsListenTopic);
            }

            if (options.Messages.Count > 0)
            {
                opts.Publish(pubExpr =>
                {
                    foreach (var (eventName, messageType) in options.Messages)
                    {
                        var message = pubExpr.Message(messageType);

                        if (isKafka)
                            message.ToKafkaTopic(eventName);
                        else
                            message.ToRabbitQueue(eventName);
                    }
                });
            }

            // This will direct Wolverine to try to ensure that all
            // referenced Kafka topics exist at application start up
            // time
            opts.Services.AddResourceSetupOnStartup();

            opts.UseSystemTextJsonForSerialization(c =>
            {
                c.Converters.Add(new ActivityContextConverter());
            });

            foreach (var (type, batchingOptions) in options.BatchConfigurations)
                opts.BatchMessagesOf(type, batchingOptions);
        });

        return builder;
    }
}
