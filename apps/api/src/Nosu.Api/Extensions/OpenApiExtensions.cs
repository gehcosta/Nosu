using Scalar.AspNetCore;

namespace Nosu.Api.Extensions;

internal static class OpenApiExtensions
{
    public static IServiceCollection AddNosuOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "Nōsu API";
                document.Info.Version = "v1";
                document.Info.Description = "API da plataforma de organização doméstica compartilhada Nōsu.";
                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static WebApplication MapNosuOpenApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi("/openapi/{documentName}.json").AllowAnonymous();
            app.MapScalarApiReference(options =>
            {
                options.WithTitle("Nōsu API Reference");
            }).AllowAnonymous();
        }

        return app;
    }
}
