using FluentValidation;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TmsApi.Application.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        // If no validators are registered for this command, proceed directly
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        
        // Execute all validators
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(f => f is not null)
            .ToList();

        // If any validation errors exist, halt and throw
        if (failures.Count > 0)
            throw new ValidationException(failures);

        return await next();
    }
}