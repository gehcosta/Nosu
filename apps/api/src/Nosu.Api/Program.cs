using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Nosu.Api.Extensions;
using Nosu.Api.Middleware;
using Nosu.BuildingBlocks.Application;
using Nosu.BuildingBlocks.Infrastructure;
using Nosu.BuildingBlocks.Presentation.Endpoints;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddNosuObservability();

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
});

builder.Services
    .AddApplicationBuildingBlocks(typeof(Program).Assembly)
    .AddInfrastructureBuildingBlocks(builder.Configuration)
    .AddEndpoints(typeof(Program).Assembly)
    .AddNosuOpenApi()
    .AddNosuSecurity(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseNosuSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRateLimiter();
app.UseAuthentication();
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
