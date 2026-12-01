using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ZhunanChurch.Api.Auth;
using ZhunanChurch.Api.Data;
using ZhunanChurch.Api.Services;
using ZhunanChurch.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddHttpClient<ISupabaseStorageService, SupabaseStorageService>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<ISupabaseJwksRetriever, SupabaseJwksRetriever>();
builder.Services.AddScoped<IImageValidationService, ImageValidationService>();
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Supabase")));
builder.Services.AddScoped<ITestimonyService, TestimonyService>();
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var allowedOrigins = builder.Environment.IsDevelopment()
    ? (configuredOrigins.Length > 0 ? configuredOrigins : ["http://localhost:5173", "http://127.0.0.1:5173"])
    : configuredOrigins;
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(allowedOrigins)
    .WithHeaders("Authorization", "Content-Type")
    .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")));
var projectUrl = (builder.Configuration["Supabase:ProjectUrl"] ?? "https://invalid.invalid").TrimEnd('/');
{
    var issuer = $"{projectUrl}/auth/v1";
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true, ValidateIssuer = true, ValidIssuer = issuer,
            ValidateAudience = true, ValidAudience = "authenticated", ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1), NameClaimType = "sub", RoleClaimType = "role",
            RequireSignedTokens = true, RequireExpirationTime = true, RequireAudience = true,
            ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256]
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (string.IsNullOrWhiteSpace(context.Principal?.FindFirst("sub")?.Value))
                    context.Fail("The subject claim is required.");
                return Task.CompletedTask;
            }
        };
    });
    builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<ISupabaseJwksRetriever>((options, retriever) =>
    {
        options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>($"{issuer}/.well-known/jwks.json", retriever, new HttpDocumentRetriever { RequireHttps = true })
        { AutomaticRefreshInterval = TimeSpan.FromHours(12), RefreshInterval = TimeSpan.FromMinutes(5) };
    });
}
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, AdminAuthorizationHandler>();
builder.Services.AddAuthorization(options => options.AddPolicy("AdminOnly", policy =>
{
    policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
    policy.RequireAuthenticatedUser();
    policy.AddRequirements(new AdminRequirement());
}));
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
        { Name = "Authorization", Type = Microsoft.OpenApi.SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", In = Microsoft.OpenApi.ParameterLocation.Header });
        options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
        { [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", document)] = [] });
    });
}
var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
var developmentCommand = args.FirstOrDefault(argument => argument is "--database-preflight" or "--seed-dev-data" or "--verify-dev-data");
if (developmentCommand is not null)
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Development database tools can only run in Development environment.");
    await DevelopmentDatabaseTool.RunAsync(app.Services, developmentCommand);
    return;
}
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
