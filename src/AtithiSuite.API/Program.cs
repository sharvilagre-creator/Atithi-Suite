using System.Text;
using AtithiSuite.API.Filters;
using AtithiSuite.API.Middleware;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Validators;
using AtithiSuite.Infrastructure;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Threading.RateLimiting;

// ── Bootstrap Serilog early so startup errors are logged ──────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, svc, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(svc)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341"));

    // ── Infrastructure (EF Core, Dapper, repositories, JWT) ───────────────────
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── Application services ──────────────────────────────────────────────────
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IHotelService, HotelService>();
    builder.Services.AddScoped<IHotelPropertyManagementService, HotelPropertyManagementService>();
    builder.Services.AddScoped<IRoomService, RoomService>();
    builder.Services.AddScoped<IRoomSetupService, RoomSetupService>();
    builder.Services.AddScoped<IBookingService, BookingService>();
    builder.Services.AddScoped<IReviewService, ReviewService>();

    // ── FluentValidation ──────────────────────────────────────────────────────
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

    // ── Controllers + ValidationFilter ────────────────────────────────────────
    builder.Services.AddControllers(opts => opts.Filters.Add<ValidationFilter>());

    // ── JWT Authentication ────────────────────────────────────────────────────
    var jwtKey = builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("JWT Key not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            opts.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer           = true,
                ValidateAudience         = true,
                ValidateLifetime         = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer              = builder.Configuration["Jwt:Issuer"],
                ValidAudience            = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ClockSkew                = TimeSpan.Zero
            };
        });

    builder.Services.AddAuthorization();

    // ── CORS ──────────────────────────────────────────────────────────────────
    var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173"];

    builder.Services.AddCors(opts => opts.AddPolicy("VueDev", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

    // ── Rate Limiting ─────────────────────────────────────────────────────────
    builder.Services.AddRateLimiter(opts =>
    {
        opts.AddFixedWindowLimiter("LoginPolicy", o =>
        {
            o.Window          = TimeSpan.FromMinutes(1);
            o.PermitLimit     = 5;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("SearchPolicy", o =>
        {
            o.Window          = TimeSpan.FromMinutes(1);
            o.PermitLimit     = 30;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.AddFixedWindowLimiter("BookingPolicy", o =>
        {
            o.Window          = TimeSpan.FromMinutes(1);
            o.PermitLimit     = 10;
            o.QueueLimit      = 0;
            o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opts.RejectionStatusCode = 429;
    });

    // ── Swagger / OpenAPI ─────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(opts =>
    {
        opts.SwaggerDoc("v1", new() { Title = "Atithi Suite API", Version = "v1" });

        // JWT Bearer input in Swagger
        opts.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            In           = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description  = "Enter JWT token (without 'Bearer ' prefix)"
        });
        opts.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id   = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    // ── Build + Pipeline ──────────────────────────────────────────────────────
    var app = builder.Build();

    app.UseMiddleware<ExceptionMiddleware>();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }
    app.UseCors("VueDev");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application failed to start.");
}
finally
{
    Log.CloseAndFlush();
}

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

public partial class Program;
