using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;

namespace TmsApi.Application.Behaviors;

public class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var requestName = typeof(TRequest).Name;
        
        // Use the active parent trace ID if available, or generate a clean Guid segment
        var correlationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N")[..8].ToUpper();
        var stopwatch = Stopwatch.StartNew();

        // Open the structured logging scope
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["RequestName"] = requestName,
            ["CorrelationId"] = correlationId
        });

        logger.LogInformation("Handling {RequestName} (cid={CorrelationId})", requestName, correlationId);

        try
        {
            var response = await next();
            stopwatch.Stop();
            
            logger.LogInformation(
                "Handled {RequestName} in {ElapsedMs}ms (cid={CorrelationId})",
                requestName, stopwatch.ElapsedMilliseconds, correlationId);

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            logger.LogError(ex,
                "Failed {RequestName} after {ElapsedMs}ms (cid={CorrelationId})",
                requestName, stopwatch.ElapsedMilliseconds, correlationId);

            throw; // Re-throw the exception so it propagates to our exception handler
        }
    }
}