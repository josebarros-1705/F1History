using F1Portal.Api.Common.Behaviors;
using F1Portal.Api.Common.ExceptionHandling;
using F1Portal.Api.Common.Extensions;
using F1Portal.Api.Common.Integrations.F1Circuits;
using F1Portal.Api.Common.Integrations.Jolpica;
using F1Portal.Api.Common.Integrations.OpenF1;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.ExternalClients.OpenF1;
using F1Portal.Api.Features.Drivers.Queries;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Scalar.AspNetCore;

const string clientDevCorsPolicy = "ClientDev";

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
});
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(clientDevCorsPolicy, policy => policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddHttpClient<JolpicaClient>(client =>
    client.BaseAddress = new Uri("https://api.jolpi.ca/ergast/f1/"))
    .AddStandardResilienceHandler();

builder.Services.AddHttpClient<OpenF1Client>(client =>
    client.BaseAddress = new Uri("https://api.openf1.org/v1/"))
    .AddStandardResilienceHandler();

builder.Services.AddHttpClient<JolpicaApiClient>(client =>
    client.BaseAddress = new Uri("https://api.jolpi.ca/ergast/f1/"))
    .AddStandardResilienceHandler();

// Pinned to a commit so upstream edits can never silently change imported track geometry.
builder.Services.AddHttpClient<F1CircuitsClient>(client =>
    client.BaseAddress = new Uri(
        "https://raw.githubusercontent.com/bacinger/f1-circuits/394d8fbe70ef2c0b0c8d23ff7bee61fa09606055/"))
    .AddStandardResilienceHandler();

builder.Services.AddHttpClient<OpenF1TeamClient>(client =>
    client.BaseAddress = new Uri("https://api.openf1.org/v1/"))
    .AddStandardResilienceHandler();

builder.Services.AddHybridCache();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddScoped<SeasonResolver>();
builder.Services.AddScoped<ImportFreshness>();
builder.Services.AddScoped<ImportRunner>();
builder.Services.AddHostedService<ImportScheduler>();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // UI at /scalar/v1
    app.UseCors(clientDevCorsPolicy);

    // Development only: pulling a branch with a new migration otherwise leaves the local
    // database a schema behind, and the first thing to notice is the import failing on a
    // missing table. Production migrations stay a deliberate, separate step.
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.MapGet("/health/live", () => TypedResults.Ok("healthy"))
    .ExcludeFromDescription();

app.MapEndpoints();

app.Run();

public partial class Program;
