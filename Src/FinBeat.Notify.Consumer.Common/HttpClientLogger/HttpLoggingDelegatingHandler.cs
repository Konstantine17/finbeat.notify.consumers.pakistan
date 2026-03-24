using System.Net.Http.Headers;
using Microsoft.Extensions.Http.Logging;
using Microsoft.Extensions.Logging;

namespace FinBeat.Notify.Consumer.Common.HttpClientLogger;

internal partial class HttpClientLogger(ILogger<HttpClientLogger> logger) : IHttpClientAsyncLogger
{
    private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Cookie",
        "Set-Cookie",
        "Proxy-Authorization",
        "X-Api-Key",
        "X-Auth-Token"
    };

    private static string FormatHeaders(HttpHeaders headers)
    {
        return string.Join("\n", headers.Select(h =>
            SensitiveHeaders.Contains(h.Key)
                ? $"{h.Key}: [redacted]"
                : $"{h.Key}: {string.Join(", ", h.Value)}"
        ));
    }

    public async ValueTask<object?> LogRequestStartAsync(HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        var requestHeaders = FormatHeaders(request.Headers);
        var httpVersion = $"HTTP/{request.Version.ToString()}";
        var requestBody = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Logger.LogRequest(logger, request.Method, request.RequestUri, httpVersion, requestHeaders, requestBody);
        return request;
    }

    public async ValueTask LogRequestStopAsync(object? context, HttpRequestMessage request, HttpResponseMessage response,
        TimeSpan elapsed, CancellationToken cancellationToken = default)
    {
        var responseHeaders = FormatHeaders(response.Headers);
        var httpVersion = $"HTTP/{response.Version.ToString()}";
        var responseBody = response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync(cancellationToken);
        Logger.LogResponse(logger, elapsed.TotalMilliseconds, httpVersion, (int)response.StatusCode, responseHeaders, responseBody);
    }

    public async ValueTask LogRequestFailedAsync(object? context, HttpRequestMessage request, HttpResponseMessage? response,
        Exception exception, TimeSpan elapsed, CancellationToken cancellationToken = default)
    {
        var responseHeaders = response != null ? FormatHeaders(response.Headers) : string.Empty;
        var httpVersion = response != null ? $"HTTP/{response.Version.ToString()}" : string.Empty;
        var responseBody = response?.Content == null ? string.Empty : await response.Content.ReadAsStringAsync(cancellationToken);
        Logger.LogError(logger, exception, elapsed.TotalMilliseconds, request.Method, request.RequestUri, httpVersion, responseHeaders, responseBody);
    }

    public object? LogRequestStart(HttpRequestMessage request)
    {
        var requestHeaders = FormatHeaders(request.Headers);
        var httpVersion = $"HTTP/{request.Version.ToString()}";
        var requestBody = request.Content == null ? string.Empty : request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        Logger.LogRequest(logger, request.Method, request.RequestUri, httpVersion, requestHeaders, requestBody);
        return request;
    }

    public void LogRequestStop(object? context, HttpRequestMessage request, HttpResponseMessage response, TimeSpan elapsed)
    {
        var responseHeaders = FormatHeaders(response.Headers);
        var httpVersion = $"HTTP/{response.Version.ToString()}";
        var responseBody = response.Content == null ? string.Empty : response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        Logger.LogResponse(logger, elapsed.TotalMilliseconds, httpVersion, (int)response.StatusCode, responseHeaders, responseBody);
    }

    public void LogRequestFailed(object? context, HttpRequestMessage request, HttpResponseMessage? response, Exception exception,
        TimeSpan elapsed)
    {
        var responseHeaders = response != null ? FormatHeaders(response.Headers) : string.Empty;
        var httpVersion = response != null ? $"HTTP/{response.Version.ToString()}" : string.Empty;
        var responseBody = response?.Content == null ? string.Empty : response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        
        Logger.LogError(logger, exception, elapsed.TotalMilliseconds, request.Method, request.RequestUri, httpVersion, responseHeaders, responseBody);
    }

    private static partial class Logger
    {
        [LoggerMessage(1, LogLevel.Information, "HTTP Request:\n{Method} {Url} {HttpVersion}\n{Headers}\n\n{Body}")]
        public static partial void LogRequest(ILogger logger, HttpMethod method, Uri? url, string httpVersion, string headers, string body);

        [LoggerMessage(2, LogLevel.Information, "HTTP Response ({Elapsed}ms):\n{HttpVersion} {StatusCode}\n{Headers}\n\n{Body}")]
        public static partial void LogResponse(ILogger logger, double elapsed, string httpVersion, int statusCode, string headers, string body);

        [LoggerMessage(3, LogLevel.Error, "HTTP Request Failed ({Elapsed}ms):\n{Method} {Url} {HttpVersion}\n{Headers}\n\n{Body}")]
        public static partial void LogError(ILogger logger, Exception exception, double elapsed, HttpMethod method, Uri? url, string httpVersion, string headers, string body);
    }
}
