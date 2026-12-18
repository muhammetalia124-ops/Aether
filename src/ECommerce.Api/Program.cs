using ECommerce.Api.Configuration;
using ECommerce.Api.Middlewares;
using ECommerce.Application;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Infrastructure;
using ECommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["JWT_KEY"] ?? builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "JWT_KEY eksik veya cok kisa. .env dosyasina en az 32 karakterlik rastgele bir JWT_KEY yazin.");
builder.Configuration["Jwt:Key"] = jwtKey;

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "E-Commerce API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT token"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (context.Principal?.IsInRole("courier") == true)
                {
                    var claim = context.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (!Guid.TryParse(claim, out var courierId)) { context.Fail("Geçersiz kurye oturumu."); return; }
                    var db = context.HttpContext.RequestServices.GetRequiredService<ECommerceDbContext>();
                    var active = await db.Users.AsNoTracking().AnyAsync(u => u.Id == courierId && u.Role == "courier" && u.IsActive);
                    if (!active) context.Fail("Kurye hesabı aktif değil.");
                }
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ecommerce-api",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ecommerce-client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("admin"));
    options.AddPolicy("CourierOnly", policy => policy.RequireRole("courier"));
    options.AddPolicy("NotCourier", policy => policy.RequireRole("customer", "admin"));
});

builder.Services.AddApiRateLimiting();

var app = builder.Build();

try
{
    await DbInitializer.InitializeAsync(app.Services);
}
catch (Exception ex)
{
    var initLogger = app.Services.GetRequiredService<ILogger<Program>>();
    initLogger.LogError(ex, "Veritabani hazirlanamadi. .env icindeki DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD ayarlarini kontrol edin.");
    throw;
}

app.UseApiExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

// SPA-style fallback: any non-API GET serves the shell
app.MapFallbackToFile("index.html");

app.Run();
