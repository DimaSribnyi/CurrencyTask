using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using Asp.Versioning;
using AspNetCoreRateLimit;
using CurrencyServices.Options;
using CurrencyServices.Services;
using CurrencyServices.Services.Interfaces;
using CurrencyServices.Static;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Polly;
using Polly.Extensions.Http;
using Serilog;

namespace CurrencyAPI;

[ExcludeFromCodeCoverage]
public static class WebExtensions
{
    public static void AddHttpClients(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("ThirdPartyApiOptions").Get<ThirdPartyApiOptions>()!;

        services.AddHttpClient<FrankfurterClient>(AppConstants.FrankfurtHttpClient, client =>
        {
            client.BaseAddress = new Uri(options.FrankfurterApiLink ??
                                         throw new InvalidOperationException("FrankfurterApiLink is required"));
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        }).AddPolicyHandler((serviceProvider, request) => // retry policy
        {
            var logger = serviceProvider.GetRequiredService<ILogger<FrankfurterClient>>();

            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
                .WaitAndRetryAsync(
                    retryCount: 1,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryAttempt, _) =>
                    {
                        var statusCode = outcome.Result?.StatusCode;
                        logger.LogWarning(
                            "Retry {RetryAttempt} for {Method} {Uri}. Waiting {Delay}s. StatusCode: {StatusCode}",
                            retryAttempt,
                            request.Method,
                            request.RequestUri,
                            timespan.TotalSeconds,
                            statusCode?.ToString() ?? "Exception"
                        );
                    }
                );
        }).AddPolicyHandler((serviceProvider, _) => //circuit breaker policy
        {
            var logger = serviceProvider.GetRequiredService<ILogger<FrankfurterClient>>();

            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 5,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (outcome, breakDelay) =>
                    {
                        logger.LogWarning("Circuit breaker triggered! Breaking for {Delay}s due to: {Reason}",
                            breakDelay.TotalSeconds,
                            outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                    },
                    onReset: () => logger.LogInformation("Circuit breaker reset."),
                    onHalfOpen: () => logger.LogInformation("Circuit breaker half-open: testing next call.")
                );
        });
    }

    public static void AddIpRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<IpRateLimitOptions>(configuration.GetSection("IpRateLimiting"));
        services.AddSingleton<IIpPolicyStore, MemoryCacheIpPolicyStore>();
        services.AddSingleton<IRateLimitCounterStore, MemoryCacheRateLimitCounterStore>();
        services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
        services.AddSingleton<IProcessingStrategy, AsyncKeyLockProcessingStrategy>();
    }

    public static void AddAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["JwtAuthOptions:Issuer"],
                    ValidAudience = configuration["JwtAuthOptions:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JwtAuthOptions:Key"]!))
                };
            });
    }

    public static void AddLoggingAndTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .CreateLogger();

        services.AddLogging();

        services.AddOpenTelemetry()
            .WithTracing(builder =>
            {
                builder
                    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("MyService"))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation(options =>
                    {
                        options.EnrichWithHttpRequestMessage = (activity, request) =>
                        {
                            activity.SetTag("http.request_url", request.RequestUri?.ToString());

                            if (request.RequestUri?.Host.Contains("frankfurter.app") == true)
                            {
                                activity.SetTag("external.frankfurter", true);
                            }
                        };

                        options.EnrichWithHttpResponseMessage = (activity, response) =>
                        {
                            activity.SetTag("http.status_code", (int)response.StatusCode);
                        };

                        options.EnrichWithException = (activity, exception) =>
                        {
                            activity.SetTag("http.exception", exception.Message);
                        };
                    })
                    .AddConsoleExporter();
            });
    }

    public static void AddSwaggerGenAndVersioning(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;

            options.ApiVersionReader = ApiVersionReader.Combine(
                new HeaderApiVersionReader("x-api-version"),
                new QueryStringApiVersionReader("api-version")
            );
        });

        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen();
    }

    public static void AddScopedServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IFrankfurterClient, FrankfurterClient>();
        services.AddScoped<ICurrencyService, CurrencyService>();
        services.AddScoped<ICurrencyConverterFactory, CurrencyConverterFactory>();
        services.AddScoped<FrankfurterCurrencyConverterService>();
        services.Configure<CurrencyOptions>(configuration.GetSection("CurrencyOptions"));

        services.AddMemoryCache();
    }
}