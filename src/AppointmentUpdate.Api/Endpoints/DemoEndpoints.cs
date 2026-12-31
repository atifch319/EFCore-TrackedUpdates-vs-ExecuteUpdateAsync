using AppointmentUpdate.Infrastructure.Services;

namespace AppointmentUpdate.Api.Endpoints;

public static class DemoEndpoints
{
    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/demo/reset", async (
            DatabaseBootstrapper bootstrapper,
            IHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            if (!environment.IsDevelopment() && environment.EnvironmentName != "Demo")
            {
                return Results.NotFound();
            }

            await bootstrapper.ResetBenchmarkDataAsync(cancellationToken);
            return Results.Ok(new { Reset = true });
        });

        return app;
    }
}
