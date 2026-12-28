using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.Middleware;
using ManaRythuSeva.Api.Models;
using ManaRythuSeva.Api.Repositories;
using ManaRythuSeva.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddControllers();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? throw new InvalidOperationException("Cors:AllowedOrigins must be configured.");
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("At least one CORS origin must be configured.");
}
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

var jwtKeyValue = builder.Configuration["Authentication:Jwt:Key"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Key must be configured.");
byte[] jwtKey;
try
{
    jwtKey = Convert.FromBase64String(jwtKeyValue);
}
catch (FormatException exception)
{
    throw new InvalidOperationException("Authentication:Jwt:Key must be a base64-encoded key.", exception);
}

if (jwtKey.Length < 32)
{
    throw new InvalidOperationException("Authentication:Jwt:Key must contain at least 32 bytes.");
}

var jwtIssuer = builder.Configuration["Authentication:Jwt:Issuer"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Issuer must be configured.");
var jwtAudience = builder.Configuration["Authentication:Jwt:Audience"]
    ?? throw new InvalidOperationException("Authentication:Jwt:Audience must be configured.");
if (!int.TryParse(builder.Configuration["Authentication:Jwt:ExpiryMinutes"], out var jwtExpiryMinutes) ||
    jwtExpiryMinutes is < 1 or > 1440)
{
    throw new InvalidOperationException("Authentication:Jwt:ExpiryMinutes must be between 1 and 1440.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapGet("/db/health", async (ApplicationDbContext dbContext) =>
{
    var connected = await dbContext.Database.CanConnectAsync();
    return connected
        ? Results.Ok(new { database = "mana_rythu_seva", status = "connected" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
