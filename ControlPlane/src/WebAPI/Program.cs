using System.Security.Claims;
using System.Text;
using Application;
using Infrastructure;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using WebAPI.BackgroundServices;
using WebAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Register application services
builder.Services.AddControllers();

// Register Application services
builder.Services.AddApplication();

// Register Infrastructure services
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<TenantProvisioningWorker>();

// Register OpenAPI and Swagger
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

// builder.Services.AddSwaggerGen();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT access token.",
        }
    );

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

// Read JWT configuration.
var jwtSection = builder.Configuration.GetSection("Jwt");

var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];
var jwtSecretKey = jwtSection["SecretKey"];

if (
    string.IsNullOrWhiteSpace(jwtIssuer)
    || string.IsNullOrWhiteSpace(jwtAudience)
    || string.IsNullOrWhiteSpace(jwtSecretKey)
)
{
    throw new InvalidOperationException(
        "JWT configuration is incomplete. Check Jwt settings and User Secrets."
    );
}

byte[] jwtKeyBytes;

try
{
    jwtKeyBytes = Convert.FromBase64String(jwtSecretKey);
}
catch (FormatException)
{
    throw new InvalidOperationException("JWT SecretKey must be a valid Base64 value.");
}

if (jwtKeyBytes.Length < 32)
{
    throw new InvalidOperationException("JWT SecretKey must contain at least 32 bytes.");
}

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKeyBytes),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
        };
    });

// builder.Services.AddAuthorization();
builder.Services.AddAuthorization(options =>
{
    // Full platform administration
    options.AddPolicy("SuperAdminOnly", policy => policy.RequireRole("SuperAdmin"));

    // Organization and tenant database management
    options.AddPolicy("OrganizationManagement", policy =>
        policy.RequireRole("SuperAdmin", "OperationsAdmin")
    );

    // Read-only access to platform information
    options.AddPolicy("PlatformReadAccess", policy =>
        policy.RequireRole("SuperAdmin", "OperationsAdmin", "SupportAdmin", "ReadOnlyAdmin")
    );

    // Support operations
    options.AddPolicy("SupportAccess", policy => policy.RequireRole("SuperAdmin", "SupportAdmin"));
});

var app = builder.Build();

// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();
