using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ScienceActivityAgent.Api.Endpoints;
using ScienceActivityAgent.Api.Services;
using ScienceActivityAgent.Application.Services;
using ScienceActivityAgent.Domain.Validation;
using ScienceActivityAgent.Agent;
using ScienceActivityAgent.Infrastructure;
using ScienceActivityAgent.Infrastructure.Options;
using ScienceActivityAgent.Infrastructure.Persistence;
using ScienceActivityAgent.Infrastructure.Search;
using ScienceActivityAgent.Observability;

var builder = WebApplication.CreateBuilder(args);

var databasePath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "data", "activities.db"));
var experimentsPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "data", "experiments"));
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Activities")))
{
    builder.Configuration["ConnectionStrings:Activities"] = $"Data Source={databasePath}";
}

builder.Services.AddScienceActivityObservability(builder.Configuration);
builder.Services.AddScienceActivityInfrastructure(builder.Configuration, enableDemoFaults: builder.Environment.IsDevelopment());
builder.Services.AddActivityAgent();
builder.Services.AddScoped<ActivityService>();
builder.Services.AddSingleton<ActivityValidator>();
builder.Services.AddSingleton<ExecutionGate>();
builder.Services.Configure<AgentTimeoutOptions>(builder.Configuration.GetSection("Agent"));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<ActivityDbContext>().Database.EnsureCreatedAsync();
}

if (args.Contains("--load-catalog"))
{
    using var scope = app.Services.CreateScope();
    var loader = scope.ServiceProvider.GetRequiredService<ExperimentIndexLoader>();
    await loader.EnsureIndexAsync(CancellationToken.None);
    var experiments = await ExperimentCatalogFiles.LoadAsync(experimentsPath, CancellationToken.None);
    var loaded = await loader.UpsertAsync(experiments, CancellationToken.None);
    Console.WriteLine($"Catálogo cargado: {loaded} fichas en el índice.");
    return;
}

app.MapOpenApi();
app.UseCors();
app.MapHealthEndpoints();
app.MapActivityEndpoints();

app.Run();
