using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Nosu.Api.Extensions;
using Nosu.Api.Middleware;
using Nosu.BuildingBlocks.Application;
using Nosu.BuildingBlocks.Infrastructure;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Nosu.Modules.Identity.Application;
using Nosu.Modules.Identity.Infrastructure;
using Nosu.Modules.Identity.Presentation;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddNosuObservability();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = builder.Configuration.GetValue<int?>("ForwardedHeaders:ForwardLimit") ?? 2;

    if (!builder.Environment.IsDevelopment())
    {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks();

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies =
    [
        typeof(Program),
        typeof(IdentityApplicationAssembly),
    ];
});

builder.Services
    .AddApplicationBuildingBlocks(
        typeof(Program).Assembly,
        typeof(IdentityApplicationAssembly).Assembly)
    .AddInfrastructureBuildingBlocks(builder.Configuration)
    .AddIdentityModule(builder.Configuration)
    .AddEndpoints(
        typeof(Program).Assembly,
        typeof(IdentityPresentationAssembly).Assembly)
    .AddNosuOpenApi()
    .AddNosuSecurity(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseNosuSecurityHeaders();
app.UseCors(SecurityExtensions.WebCorsPolicy);

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<UserLogContextMiddleware>();
app.UseAuthorization();

app.MapNosuOpenApi();
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
}).AllowAnonymous();
app.MapEndpoints();

await app.RunAsync();

public partial class Program;
