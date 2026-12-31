using System.Text;
using Mandai.Api.Models;
using Mandai.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("MandaiDb")))
{
    throw new InvalidOperationException(
        "Configure ConnectionStrings__MandaiDb for the current environment.");
}

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(new ApiError("invalid_request", "The JSON request is invalid."));
});
builder.Services.AddOpenApi();
if (builder.Environment.IsDevelopment())
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options =>
        options.AddPolicy("FlutterDevelopment", policy =>
            policy
                .SetIsOriginAllowed(origin =>
                    allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
                    (Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                     uri.Scheme == Uri.UriSchemeHttp &&
                     uri.IsLoopback))
                .AllowAnyHeader()
                .AllowAnyMethod()));
}
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>("sql-server");
builder.Services.AddSingleton<SqlDatabase>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<OtpService>();
builder.Services.AddSingleton<AccessService>();
builder.Services.AddScoped<ReceiptFieldConfigurationService>();
builder.Services.AddScoped<IOtaGalePricingService, OtaGalePricingService>();
builder.Services.AddScoped<IRequestIdempotencyService, RequestIdempotencyService>();
builder.Services.AddScoped<CustomerPtnLookupService>();
builder.Services.AddScoped<ReceiptFinancialSummaryService>();
builder.Services.AddScoped<Market2ReceiptPricingService>();

var jwtKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("Set Jwt__SigningKey to a random secret of at least 32 bytes.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "Mandai.Api",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "Mandai.Mobile",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new ApiError("server_error", "An unexpected server error occurred."));
}));
app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.UseCors("FlutterDevelopment");
}
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health/live", () => TypedResults.Ok(new { status = "Healthy" }))
    .AllowAnonymous()
    .WithName("Liveness")
    .WithSummary("Confirms the API process is responsive.");
app.MapHealthChecks("/health/ready", new HealthCheckOptions())
    .AllowAnonymous();
app.MapOpenApi();
app.MapControllers();
app.Run();

public partial class Program;
