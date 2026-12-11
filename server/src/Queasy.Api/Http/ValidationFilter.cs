using FluentValidation;

namespace Queasy.Api.Http;

/// <summary>
/// Validates the request body of type <typeparamref name="T"/> and answers 400 with a
/// ValidationProblemDetails. Besides the readable messages in <c>errors</c>, an <c>errorCodes</c>
/// extension carries stable codes per field that the client translates.
/// </summary>
internal sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var input = context.Arguments.OfType<T>().FirstOrDefault();
        if (input is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: "The request body is missing.");
        }

        var result = await validator.ValidateAsync(input, context.HttpContext.RequestAborted);
        if (result.IsValid)
        {
            return await next(context);
        }

        var byField = result.Errors.GroupBy(e => ToCamelCasePath(e.PropertyName)).ToList();

        return TypedResults.ValidationProblem(
            errors: byField.ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()),
            extensions: new Dictionary<string, object?>
            {
                ["errorCodes"] = byField.ToDictionary(g => g.Key, g => g.Select(e => e.ErrorCode).Distinct().ToArray()),
            });
    }

    // "Questions[0].Options" -> "questions[0].options", matching the JSON the client sent.
    private static string ToCamelCasePath(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(segment =>
            segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));
}

internal static class ValidationFilterExtensions
{
    public static RouteHandlerBuilder Validate<T>(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter<ValidationFilter<T>>().ProducesValidationProblem();
}
