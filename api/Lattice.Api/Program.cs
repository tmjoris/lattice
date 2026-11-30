using Lattice.Api.Data;
using Lattice.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LatticeDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Lattice"))
    .UseSnakeCaseNamingConvention()
    // The API never writes, so skip EF's change tracking on every query.
    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();               // OpenAPI document at /openapi/v1.json
app.MapHealthChecks("/health");
app.MapLatticeEndpoints();

app.Run();

// Lets the integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;
