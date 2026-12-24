using Microsoft.AspNetCore.Diagnostics;

namespace AuthApi;

public class ConflictException(string message) : Exception(message);
public class UnauthorizedAppException() : Exception("Перевірте дані для входу або токен");

public static class Errors
{
    public static int Status(Exception? error) => error switch
    {
        ArgumentException => 400,
        ConflictException => 409,
        UnauthorizedAppException => 401,
        KeyNotFoundException => 404,
        _ => 500
    };

    public static Task Write(HttpContext context)
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        int code = Status(error);
        return Results.Problem(statusCode: code, instance: context.Request.Path,
            detail: code == 500 ? "Помилка сервера" : error?.Message,
            extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier })
            .ExecuteAsync(context);
    }
}
