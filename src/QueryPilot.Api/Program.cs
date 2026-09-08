using QueryPilot.Api.Extensions;
using QueryPilot.Api.Middleware;
using QueryPilot.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// --- Services ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "QueryPilot API",
        Version = "v1",
        Description = "AI-powered natural language to SQL assistant for PostgreSQL, with a safety-validated execution pipeline."
    });
});

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddQueryPilotCors(builder.Configuration);

builder.Services.AddHealthChecks();

var app = builder.Build();

// --- Middleware pipeline ---
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "QueryPilot API v1");
    });
}

app.UseCors("QueryPilotFrontend");
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program { }
