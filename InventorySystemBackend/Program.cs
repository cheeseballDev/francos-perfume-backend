using InventorySystemBackend.Data;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.AuditLogServices;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DatabaseServices;
using InventorySystemBackend.Services.DeliveryServices;
using InventorySystemBackend.Services.DiscountServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using InventorySystemBackend.Services.ForecastingServices;
using InventorySystemBackend.Services.InventoryServices;
using InventorySystemBackend.Services.LoginServices;
using InventorySystemBackend.Services.ProductServices;
using InventorySystemBackend.Services.RequestServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text.Json;
using System.Text;
using InventorySystemBackend.Services.TransactionServices;
using QuestPDF.Infrastructure;
using InventorySystemBackend.Services.AuthServices;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("GeminiService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ThirdPartyAPI:BaseUrl"]!);
    client.DefaultRequestHeaders.Add("x-goog-api-key", builder.Configuration["ThirdPartyAPI:ApiKey"]!);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromMinutes(5);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "https://francos-perfume-frontend-production.up.railway.app")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("Content-Disposition");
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
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

builder.Services.AddHostedService<LowStockCheckerService>();
builder.Services.AddHostedService<OTPCleanupService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
//app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run($"http://*:{port}");