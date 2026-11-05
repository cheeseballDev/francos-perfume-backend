using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using InventorySystemBackend.Data;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.AuditLogServices;
using InventorySystemBackend.Services.AuthServices;
using InventorySystemBackend.Services.DatabaseServices;
using InventorySystemBackend.Services.DeliveryServices;
using InventorySystemBackend.Services.DiscountServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using InventorySystemBackend.Services.ForecastingServices;
using InventorySystemBackend.Services.InventoryServices;
using InventorySystemBackend.Services.LoginServices;
using InventorySystemBackend.Services.ProductServices;
using InventorySystemBackend.Services.ReplacementServices;
using InventorySystemBackend.Services.RequestServices;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QuestPDF.Infrastructure;
using System.Text;
using System.Text.Json;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

string pathToFirebaseConfig = Path.Combine(builder.Environment.ContentRootPath, "onefranco-3000e-firebase-adminsdk-fbsvc-913cc9dc28.json");
if (FirebaseApp.DefaultInstance == null)
{
    if (!File.Exists(pathToFirebaseConfig))
    {
        throw new FileNotFoundException("Firebase service account credentials were not found", pathToFirebaseConfig);
    }

    FirebaseApp.Create(new AppOptions
    {
        Credential = CredentialFactory.FromFile<ServiceAccountCredential>(pathToFirebaseConfig).ToGoogleCredential()
    });
}

builder.Services.AddHttpClient("Brevo", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

/*
builder.Services.AddHttpClient("GeminiService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ThirdPartyAPI:BaseUrl"]!);
    client.DefaultRequestHeaders.Add("x-goog-api-key", builder.Configuration["ThirdPartyAPI:ApiKey"]!);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromMinutes(5);
});
*/

builder.Services.AddHttpClient("ClaudeService", c =>
{
    c.BaseAddress = new Uri("https://api.anthropic.com/");
    c.DefaultRequestHeaders.Add("x-api-key", builder.Configuration["ClaudeApi:ApiKey"]);
    c.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    c.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "https://francos-perfume-frontend-production.up.railway.app", "https://francosperfume.shop")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("Content-Disposition", "X-Session-Revoked");
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAndroid",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    const string schemeId = "Bearer";

    options.AddSecurityDefinition(schemeId, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token only"
    });

    options.AddSecurityRequirement(document =>
    {
        return new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document),
            new List<string>()
        }
    };
    });
});

builder.Services.AddDbContext<DatabaseContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("ConnString"),
        npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 10,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorCodesToAdd: null);

            npgsqlOptions.CommandTimeout(60);
        });
});
    

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; //gawing true sa final product
    options.SaveToken = true;
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidIssuer = builder.Configuration["JwtConfig:Issuer"],
        ValidAudience = builder.Configuration["JwtConfig:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtConfig:Key"]!)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var dbContext = context.HttpContext.RequestServices.GetRequiredService<DatabaseContext>();
            var employeeIdClaim = context.Principal?.FindFirst("employee_id")?.Value;
            var tokenVersionClaim = context.Principal?.FindFirst("token_version")?.Value;

            if (int.TryParse(employeeIdClaim, out int employeeId) && int.TryParse(tokenVersionClaim, out int tokenVersion))
            {
                var currentVersion = await dbContext.EmployeeAuths
                    .Where(x => x.EmployeeId == employeeId)
                    .Select(x => x.TokenVersion)
                    .FirstOrDefaultAsync();

                if (currentVersion != tokenVersion)
                {
                    context.HttpContext.Items["SessionRevoked"] = true;
                    context.Fail("Token revoked due to account modification");
                }
            }
            else
            {
                context.Fail("Invalid token claims");
            }
        },
        OnChallenge = context =>
        {
            if (context.HttpContext.Items.ContainsKey("SessionRevoked"))
            {
                context.Response.Headers["X-Session-Revoked"] = "true";
            }
            return Task.CompletedTask;
        }
    };
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(int.Parse(port));
});

/*
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
*/

builder.Services.AddScoped<AccountArchivingService>();
builder.Services.AddScoped<ProductArchivingService>();
builder.Services.AddScoped<AccountCreationService>();
builder.Services.AddScoped<AccountUpdateAuthService>();
builder.Services.AddScoped<AccountUpdateProfileService>();
builder.Services.AddScoped<DiscountApplyingService>();
builder.Services.AddScoped<POSInventoryService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<POSService>();
builder.Services.AddScoped<ProductAddingService>();
builder.Services.AddScoped<ProductUpdatingService>();
builder.Services.AddScoped<CreateRequestService>();
builder.Services.AddScoped<CancelRequestService>();
builder.Services.AddScoped<RequestApprovalService>();
builder.Services.AddScoped<CreateFromRequestService>();
builder.Services.AddScoped<ReceiveDeliveryService>();
builder.Services.AddScoped<DeliveryDispatchService>();
builder.Services.AddScoped<DeliveryInventoryService>();
builder.Services.AddScoped<DeliveryCancelService>();
builder.Services.AddScoped<CloseRequestService>();
builder.Services.AddScoped<DiscountCreationService>();
builder.Services.AddScoped<ArchiveListDisplayService>();
builder.Services.AddScoped<AuditLogListDisplayService>();
builder.Services.AddScoped<DeliveryListDisplayService>();
builder.Services.AddScoped<DiscountListDisplayService>();
builder.Services.AddScoped<DiscountUpdateService>();
builder.Services.AddScoped<DiscountDeletionService>();
builder.Services.AddScoped<AccountListDisplayService>();
builder.Services.AddScoped<InventoryListDisplayService>();
builder.Services.AddScoped<InventoryMutationService>();
builder.Services.AddScoped<InventoryBatchService>();
builder.Services.AddScoped<POSProductListDisplayService>();
builder.Services.AddScoped<ProductListDisplayService>();
builder.Services.AddScoped<RequestListDisplayService>();
builder.Services.AddScoped<TransactionListDisplayService>();
builder.Services.AddScoped<TransactionExportService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<ForgotPasswordService>();
builder.Services.AddScoped<JWTGenerationService>();
builder.Services.AddScoped<OTPService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<DatabaseImportService>();
builder.Services.AddScoped<DatabaseExportService>();
builder.Services.AddScoped<StockForecastingService>();
builder.Services.AddScoped<AI_API_StockForecastingService>();
builder.Services.AddScoped<RevenueForecastingService>();
builder.Services.AddScoped<AuditLogExportService>();
builder.Services.AddScoped<TransactionImportService>();
builder.Services.AddScoped<KPIServices>();
builder.Services.AddScoped<BarcodeLabelService>();
builder.Services.AddScoped<BarcodeListDisplayService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<TransactionAnalyzationService>();
builder.Services.AddScoped<ForecastInsightService>();
builder.Services.AddScoped<ReplacementService>();
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

builder.Services.AddHostedService<LowStockCheckerService>();
builder.Services.AddHostedService<DataRetentionBackgroundService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
//app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("AllowAll");


app.UseRouting();

app.UseCors("AllowAll");

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (UnauthorizedAccessException ex)
    {
        if (context.Response.HasStarted) throw;
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
    catch (Exception ex)
    {
        if (context.Response.HasStarted) throw;
        Console.WriteLine(ex);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { message = $"Server error: {ex.Message}" });
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run($"http://*:{port}");