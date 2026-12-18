using ECommerce.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace ECommerce.Api.Middlewares;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, message) = exception switch
        {
            AppException appEx => (appEx.StatusCode, appEx.Message),
            _ => (500, "Beklenmeyen bir hata olustu. Lutfen tekrar deneyin.")
        };

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { message }, cancellationToken);
        return true;
    }
}

public static class ExceptionHandlingExtensions
{
    public static IApplicationBuilder UseApiExceptionHandler(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                var (statusCode, message) = exception switch
                {
                    AppException appEx => (appEx.StatusCode, appEx.Message),
                    _ => (500, "Beklenmeyen bir hata olustu. Lutfen tekrar deneyin.")
                };

                context.Response.Clear();
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { message });
            });
        });
        return app;
    }
}
