using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Tasks.Listener.Http;
using Tasks.Listener.Http.Application;
using Tasks.Listener.Http.Auth;
using Tasks.Listener.Http.Errors;
using Tasks.Listener.Http.Infrastructure;
using Tasks.Listener.Http.Infrastructure.Identity;
using Tasks.Listener.Http.Infrastructure.Persistence;
using Tasks.Listener.Http.Infrastructure.Seeding;
using Tasks.Listener.Http.Middleware;

if (Log.Logger.GetType().Name.Contains("Silent", StringComparison.Ordinal))
{
    Log.Logger = new LoggerConfiguration()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .Enrich.WithProperty("Application", "Tasks.Listener.Http")
        .WriteTo.Console(outputTemplate: SerilogOutput.Template)
        .CreateBootstrapLogger();
}

try
{
    var builder = WebApplication.CreateBuilder(args);

    var hostLogger = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .Enrich.WithProperty("Application", "Tasks.Listener.Http")
        .Enrich.With<SecretMaskingEnricher>()
        .WriteTo.Console(outputTemplate: SerilogOutput.Template)
        .WriteTo.File(
            path: "logs/listener-http-.log",
            rollingInterval: RollingInterval.Day,
            outputTemplate: SerilogOutput.Template)
        .CreateLogger();
    builder.Host.UseSerilog(hostLogger, dispose: true);

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ListenerExceptionHandler>();
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
        });
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }

        options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        });
        options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        });
    });
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ListenerHttpDbContext>("database");

    var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
    if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    {
        throw new InvalidOperationException("Jwt:SigningKey must be configured and at least 32 characters.");
    }

    var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));
    builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "User";
            options.DefaultChallengeScheme = "User";
        })
        .AddJwtBearer("User", options =>
        {
            options.TokenValidationParameters = CreateValidation(jwt.Issuer, jwt.UserAudience, signingKey);
        })
        .AddJwtBearer("Service", options =>
        {
            options.TokenValidationParameters = CreateValidation(jwt.Issuer, jwt.ServiceAudience, signingKey);
        });
    builder.Services.AddAuthorization();

    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("Tasks.Listener.Http"))
        .WithTracing(tracing =>
        {
            tracing.AddAspNetCoreInstrumentation();
            tracing.AddConsoleExporter();
        });

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync(CancellationToken.None).ConfigureAwait(false);
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseAuthentication();
    app.UseMiddleware<UserIdEnrichmentMiddleware>();
    app.UseSerilogRequestLogging(options =>
    {
        options.Logger = hostLogger;
        options.EnrichDiagnosticContext = RequestLogEnrichment.Apply;
    });
    app.UseExceptionHandler();
    app.UseStatusCodePages();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");
    await app.RunAsync().ConfigureAwait(false);
}
catch (Exception exception)
{
    Log.Fatal(exception, "Tasks.Listener.Http terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

static TokenValidationParameters CreateValidation(string issuer, string audience, SymmetricSecurityKey signingKey)
{
    return new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = signingKey,
        ClockSkew = TimeSpan.FromSeconds(30),
    };
}

/// <summary>
/// Entry point for the HTTP listener host.
/// </summary>
public partial class Program
{
}
