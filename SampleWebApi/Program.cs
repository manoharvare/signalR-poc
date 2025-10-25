using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Asset Management API",
        Version = "v1",
        Description = "API for managing assets and importing CSV data"
    });
});

// Add CORS to allow Angular frontend to communicate with backend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200", "https://localhost:4200")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Add controllers with file upload configuration
builder.Services.AddControllers();

// Add SignalR services with increased timeout for large file processing
builder.Services.AddSignalR(options => {
    // Increase timeout to 10 minutes for large file processing
    options.ClientTimeoutInterval = TimeSpan.FromMinutes(10);
    // Keep connection alive with more frequent pings
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    // Increase maximum message size for progress updates
    options.MaximumReceiveMessageSize = 102400; // 100 KB
});

// Configure file upload limits for large CSV files
builder.Services.Configure<FormOptions>(options =>
{
    // Set the limit to 200 MB (to handle your 130 MB file)
    options.MultipartBodyLengthLimit = 209715200;
});

// Configure Kestrel server limits to handle large requests
builder.WebHost.ConfigureKestrel(options =>
{
    // Set the maximum request body size to 200 MB
    options.Limits.MaxRequestBodySize = 209715200;
});

// Add Entity Framework Core with in-memory database
builder.Services.AddDbContext<SampleWebApi.Data.AssetDbContext>(options =>
    options.UseInMemoryDatabase("AssetDb"));

// Register the CSV import service
builder.Services.AddScoped<SampleWebApi.Services.CsvImportService>();

// Register the import progress service
builder.Services.AddSingleton<SampleWebApi.Services.ImportProgressService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        // Ensure the Swagger JSON endpoint is available at the expected path
        options.RouteTemplate = "swagger/{documentName}/swagger.json";
    });
    app.UseSwaggerUI(options =>
    {
        // Set Swagger UI to be the default page when the app starts
        options.RoutePrefix = string.Empty;
        // Specify the correct path to the Swagger JSON endpoint
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
    });
}

// Configure middleware pipeline in the correct order
app.UseHttpsRedirection();

// Enable serving static files from wwwroot
app.UseStaticFiles();

// Add routing middleware (required for SignalR)
app.UseRouting();

// Apply CORS policy before endpoints
app.UseCors("AllowAngularDev");

// Add endpoints after UseRouting
app.UseEndpoints(endpoints =>
{
    // Map controllers
    endpoints.MapControllers();
    
    // Map SignalR hub
    endpoints.MapHub<SampleWebApi.Hubs.ImportProgressHub>("/hubs/importProgress");
});

app.Run();
