using HospitalManagement.Application;
using HospitalManagement.Infrastructure;
using HospitalManagement.Web.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;
using AWS.Logger.SeriLog;
using Amazon;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog with explicit AWS CloudWatch configuration
// AWS credentials are loaded from ~/.aws/credentials (default credential chain)
var awsLogGroupName = builder.Configuration["AWS:CloudWatch:LogGroup"];
if (string.IsNullOrWhiteSpace(awsLogGroupName))
{
    awsLogGroupName = "/hospital-management/application-logs";
}

var awsRegion = builder.Configuration["AWS:Region"];
if (string.IsNullOrWhiteSpace(awsRegion))
{
    awsRegion = "ap-south-1";
}

// Create AWS CloudWatch sink configuration
var awsLoggerConfig = new AWS.Logger.AWSLoggerConfig
{
    LogGroup = awsLogGroupName,
    Region = awsRegion,
    LogStreamNamePrefix = $"web-app-{Environment.MachineName}-",
    LibraryLogFileName = "./logs/aws-logger-errors.txt",
    LibraryLogErrors = true,
    BatchPushInterval = TimeSpan.FromSeconds(3),
    BatchSizeInBytes = 100 * 1024 // 100KB batches
};

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.AWSSeriLog(awsLoggerConfig, textFormatter: new CompactJsonFormatter())
    .CreateBootstrapLogger();

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.AWSSeriLog(awsLoggerConfig, textFormatter: new CompactJsonFormatter()));

Log.Information("Starting Hospital Management Web Application");
Log.Information("AWS CloudWatch LogGroup: {LogGroup}, Region: {Region}", awsLogGroupName, awsRegion);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddRazorPages();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add layers
// NOTE: AddApplication() registers services first, then AddInfrastructure() overrides
// AuthService with LoginTableAuthService that uses LoginTable instead of ASP.NET Identity
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add Authentication (JWT + Cookie, without ASP.NET Identity)
// WHY: Migrated from ASP.NET Identity to use LoginTable from the scaffolded database.
// Authentication is now handled by LoginTableAuthService with JWT tokens.
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["Secret"];
if (string.IsNullOrEmpty(secretKey))
{
    throw new InvalidOperationException("JWT Secret is not configured in appsettings.json");
}
var key = Encoding.ASCII.GetBytes(secretKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "Cookie";
    options.DefaultSignInScheme = "Cookie";
    options.DefaultChallengeScheme = "Cookie";
})
.AddCookie("Cookie", options =>
{
    options.Cookie.Name = "HospitalManagement.Auth";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    
    // Handle JWT token from cookie for API authentication
    options.Events.OnValidatePrincipal = async context =>
    {
        // The cookie stores claims from the JWT token set during login
        // No additional validation needed here as JWT was validated at login
        await Task.CompletedTask;
    };
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        ClockSkew = TimeSpan.Zero
    };
});

// Add Authorization policies based on user types
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("PatientOnly", policy => policy.RequireRole("Patient"))
    .AddPolicy("DoctorOnly", policy => policy.RequireRole("Doctor"))
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"))
    .AddPolicy("DoctorOrAdmin", policy => policy.RequireRole("Doctor", "Admin"));

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Hospital Management API", Version = "v1" });

    // Add JWT Authentication
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

// Global exception handler MUST be first to catch all exceptions
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Hospital Management API v1"));
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseSerilogRequestLogging();

app.UseRouting();
app.UseCors("AllowAll");

// Add session middleware
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

app.Run();

// Make the Program class accessible for integration tests
public partial class Program { }
