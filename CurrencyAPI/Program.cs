using AspNetCoreRateLimit;
using CurrencyAPI;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

builder.Services.AddControllers();
builder.Services.AddScopedServices(builder.Configuration);
builder.Services.AddHttpClients(builder.Configuration);
builder.Services.AddLoggingAndTelemetry(builder.Configuration);
builder.Services.AddIpRateLimiting(builder.Configuration);
builder.Services.AddAuthentication(builder.Configuration);
builder.Services.AddSwaggerGenAndVersioning();
builder.Host.UseSerilog();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseIpRateLimiting();

app.UseAuthentication();
app.UseAuthorization();

app.UseSerilogRequestLogging(opts =>
{
    opts.MessageTemplate = "Handled {RequestMethod} {RequestPath} from {ClientIp} | ClientId: {ClientId} => {StatusCode} in {Elapsed:0.0000} ms";
    opts.EnrichDiagnosticContext = (diagnostics, ctx) =>
    {
        var clientId = ctx.User.FindFirst("client_id")?.Value ?? "N/A";
        diagnostics.Set("ClientId", clientId);
        diagnostics.Set("ClientIp", ctx.Connection.RemoteIpAddress?.ToString() ?? "N/A");
    };
});

app.MapControllers();
app.Map("/error", (HttpContext _) => Results.Problem("An unexpected error occurred."));

app.Run();

public abstract partial class Program {}