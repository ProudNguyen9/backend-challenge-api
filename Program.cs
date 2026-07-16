using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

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

app.UseHttpsRedirection();





app.Run();


