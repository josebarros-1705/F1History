using F1Portal.Api.Common.Behaviors;
using F1Portal.Api.Common.ExceptionHandling;
using F1Portal.Api.Common.Extensions;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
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

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // UI at /scalar/v1
    app.UseCors(clientDevCorsPolicy);
}

app.UseHttpsRedirection();

app.MapGet("/health/live", () => TypedResults.Ok("healthy"))
    .ExcludeFromDescription();

app.MapEndpoints();

app.Run();

public partial class Program;
