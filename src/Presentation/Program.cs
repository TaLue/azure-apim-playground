using Application;
using Infrastructure;
using Presentation.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Per-layer DI registration, chained the same way as the reference project.
builder.Services
    .AddPresentation()
    .AddApplication()
    .AddInfrastructure();

var app = builder.Build();

// Swagger is enabled in every environment so the playground is easy to poke at.
app.UseSwagger();
app.UseSwaggerUI();

// No authentication/authorization/CORS middleware here on purpose.
// APIM owns every policy in front of this backend.
app.MapControllers();

app.Run();
