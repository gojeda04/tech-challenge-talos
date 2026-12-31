using FluentValidation;

namespace TalosChallenge.WebApi.Application.Common
{
    public sealed class ValidationFilter<TRequest> : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
            if (validator is null)
                return await next(context);

            var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
            if (request is null)
                return Results.BadRequest("Request body is missing.");

            var validation = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            return await next(context);
        }
    }
}
