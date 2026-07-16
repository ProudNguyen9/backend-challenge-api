using System;
using AutoMapper;
using BackendChallenge.Api.Data;
using BackendChallenge.Api.Middlewares;
using BackendChallenge.Api.Repositories;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services;
using BackendChallenge.Api.Services.Interfaces;
using BackendChallenge.Api.Profiles;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using BackendChallenge.Api.Models.Dtos.Inventory;
using BackendChallenge.Api.Validators.Inventory;

var builder = WebApplication.CreateBuilder(args);

LoadDotEnvFile(builder.Environment.ContentRootPath);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
// Add services to the container.
builder.Services.AddControllers();

// Required for Swagger to discover API endpoints.
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger/OpenAPI.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Backend Challenge API",
        Version = "v1",
        Description = "Mini ERP backend for sales, purchasing and inventory management"
    });
});
var connectionString = builder.Configuration.GetConnectionString(
    "DefaultConnection"
);

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured."
    );
}

builder.Services.AddDbContext<AppDbContext>(options =>
     options.UseNpgsql(connectionString));
builder.Services.AddAutoMapper(typeof(CustomerProfile).Assembly);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IUnitRepository, UnitRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IUnitService, UnitService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IValidator<InventoryImportRequest>, InventoryImportRequestValidator>();
builder.Services.AddScoped<IValidator<InventoryExportRequest>, InventoryExportRequestValidator>();
var app = builder.Build();

// Enable Swagger in development environment.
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
app.UseHttpsRedirection();

app.MapControllers();

app.Run();

static void LoadDotEnvFile(string contentRootPath)
{
    var envPath = Path.Combine(contentRootPath, ".env");

    if (!File.Exists(envPath))
    {
        return;
    }

    foreach (var rawLine in File.ReadAllLines(envPath))
    {
        var line = rawLine.Trim();

        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
        {
            continue;
        }

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0)
        {
            continue;
        }

        var key = line[..separatorIndex].Trim();
        var value = line[(separatorIndex + 1)..].Trim();

        if (
            (value.StartsWith('"') && value.EndsWith('"'))
            || (value.StartsWith('\'') && value.EndsWith('\''))
        )
        {
            value = value[1..^1];
        }

        Environment.SetEnvironmentVariable(key, value);
    }
}


