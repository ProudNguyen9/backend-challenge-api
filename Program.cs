using System.Security.Claims;
using System.Text;
using BackendChallenge.Api.BackgroundJobs;
using BackendChallenge.Api.Data;
using BackendChallenge.Api.Middlewares;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Profiles;
using BackendChallenge.Api.Repositories;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services;
using BackendChallenge.Api.Services.Auth;
using BackendChallenge.Api.Services.Interfaces;
using BackendChallenge.Api.Swagger;
using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

Env.Load();
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Backend Challenge API",
        Version = "v1",
        Description = "Mini ERP backend for sales, purchasing and inventory management"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token only. Example: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            Array.Empty<string>()
        }
    });

    options.SchemaFilter<AssignRoleRequestSchemaFilter>();
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddAutoMapper(typeof(CustomerProfile).Assembly);

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IUnitRepository, UnitRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddScoped<ISalesOrderRepository, SalesOrderRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IDailySummaryRepository, DailySummaryRepository>();

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IUnitService, UnitService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
builder.Services.AddScoped<ISalesOrderService, SalesOrderService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IDailySummaryService, DailySummaryService>();
builder.Services.Configure<DailySummaryJobOptions>(
     builder.Configuration.GetSection("DailySummaryJob"));

builder.Services.AddHostedService<DailySummaryBackgroundJob>();

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtExpireMinutes = builder.Configuration.GetValue<int>("Jwt:ExpireMinutes");

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("JWT key is not configured.");
}

if (jwtExpireMinutes <= 0)
{
    throw new InvalidOperationException("JWT expire minutes must be greater than 0.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(RoleNames.Admin));

    options.AddPolicy("CanApproveOrders", policy =>
        policy.RequireRole(RoleNames.Admin, RoleNames.Manager));

    options.AddPolicy("CanCreateSalesOrder", policy =>
        policy.RequireRole(RoleNames.Admin, RoleNames.Staff));

    options.AddPolicy("CanManageInventory", policy =>
        policy.RequireRole(RoleNames.Admin, RoleNames.Staff));

    options.AddPolicy("CanViewInventory", policy =>
        policy.RequireRole(RoleNames.Admin, RoleNames.Staff));

    options.AddPolicy("CanViewAccounting", policy =>
        policy.RequireRole(RoleNames.Admin, RoleNames.Accountant));

    options.AddPolicy("CanViewRoles", policy =>
        policy.RequireRole(RoleNames.All));
});

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("DatabaseInitialization:Enabled"))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (builder.Configuration.GetValue<bool>("DatabaseInitialization:ApplyMigrations"))
        {
            await dbContext.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied successfully.");
        }
        else
        {
            logger.LogInformation("Database migration on startup is disabled by configuration.");
        }

        if (builder.Configuration.GetValue<bool>("DatabaseInitialization:SeedSampleData"))
        {
            var sampleDataAlreadySeeded = await dbContext.Customers
                .AsNoTracking()
                .AnyAsync(customer => customer.Code == "CUS-001");

            if (sampleDataAlreadySeeded)
            {
                logger.LogInformation("Sample data has already been seeded. Skipping sample_data.sql.");
            }
            else
            {
                var sampleDataPath = Path.Combine(
                    AppContext.BaseDirectory,
                    "database",
                    "sample_data.sql");

                if (!File.Exists(sampleDataPath))
                {
                    sampleDataPath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "database",
                        "sample_data.sql");
                }

                if (!File.Exists(sampleDataPath))
                {
                    logger.LogWarning("Sample data file was not found. Skipping sample data seeding.");
                }
                else
                {
                    var sampleDataSql = await File.ReadAllTextAsync(sampleDataPath);

                    await dbContext.Database.ExecuteSqlRawAsync(sampleDataSql);

                    logger.LogInformation("Sample data seeded successfully from {SampleDataPath}.", sampleDataPath);
                }
            }
        }
        else
        {
            logger.LogInformation("Sample data seeding on startup is disabled by configuration.");
        }
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "An error occurred while initializing the database.");
        throw;
    }
}
else
{
    app.Logger.LogInformation("Database initialization on startup is disabled by configuration.");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Backend Challenge API v1"
        );

        options.RoutePrefix = "swagger";
    });
}

app.UseMiddleware<GlobalExceptionMiddleware>();
if (builder.Configuration.GetValue<bool>("HttpsRedirection:Enabled"))
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
