using Application;
using Infrastructure;
using Presentation.Extensions;
using Presentation.Middleware;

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

// Reject requests that bypass APIM. Must run before MapControllers so it gates every
// endpoint (it exempts /swagger and is inert when Gateway:Key is empty for local dev).
// JWT/subscription-key checks still live at APIM - this is a separate, lower layer.
app.UseGatewayKey();

app.MapControllers();

app.Run();
