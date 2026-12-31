using FluentValidation;

namespace TalosChallenge.WebApi.Application.Common;

/// <summary>
/// Filtro de Minimal API que normaliza (si implementa <see cref="INormalizable{T}"/>) y valida
/// el modelo de entrada antes de ejecutar el handler del endpoint.
/// </summary>
public sealed class ValidationFilter<TRequest> : IEndpointFilter
    where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var index = -1;
        for (var i = 0; i < context.Arguments.Count; i++)
        {
            if (context.Arguments[i] is TRequest)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return Results.Problem(
                title: "Falta el body.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var model = (TRequest)context.Arguments[index]!;

        // 1. Normalizar primero para que tanto el validador como el handler reciban el dato limpio.
        if (model is INormalizable<TRequest> normalizable)
        {
            model = normalizable.Normalize();
            context.Arguments[index] = model;
        }

        // 2. Validar el modelo ya normalizado.
        var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
        if (validator is not null)
        {
            var validation = await validator.ValidateAsync(model, context.HttpContext.RequestAborted);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }
        }

        return await next(context);
    }
}
