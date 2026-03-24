using FinBeat.Notify.Consumer.Common.DependencyInjections;
using FinBeat.Notify.Consumer.WebApi;
using FinBeat.Notify.Consumer.WebApi.Endpoints.EmailReports;
using FinBeat.Notify.Consumer.WebApi.Endpoints.SmsReports;
using JasperFx;
using Microsoft.AspNetCore.HttpLogging;

var builder = WebApplication.CreateBuilder(args);


builder.ConfigureWolverine(opts =>
{

}, PresentationLayer.Assembly);

builder.ConfigureLoggingAndTracing(PresentationLayer.Name);

builder.Services.AddOpenApi();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.All;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpLogging();

app.MapEmailReportsEndpoint();
app.MapSmsReportsEndpoint();

await app.RunJasperFxCommands(args);
