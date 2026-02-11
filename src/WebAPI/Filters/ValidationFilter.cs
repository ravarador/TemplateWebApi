using Application.Common.Exceptions;
using FluentValidation;

namespace WebAPI.Filters;

public class ValidationFilter<T> : IEndpointFilter
{
    private readonly IValidator<T> _validator;

    public ValidationFilter(IValidator<T> validator)
    {
        _validator = validator;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        T? argument = default;
        foreach (var arg in context.Arguments)
        {
            if (arg is T typed)
            {
                argument = typed;
                break;
            }
        }

        if (argument == null)
            return await next(context);

        var result = await _validator.ValidateAsync(argument, context.HttpContext.RequestAborted);
        if (!result.IsValid)
        {
            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new Application.Common.Exceptions.ValidationException(errors);
        }

        return await next(context);
    }
}
