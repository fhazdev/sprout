using Sprout.Api.Features.Health;
using Sprout.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();

var app = builder.Build();

var api = app.MapGroup("/api/v1");
api.MapGetHealth();

await app.RunAsync();
