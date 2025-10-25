# Environment Configuration Guide

## What Was Changed

The Angular app has been converted from proxy-based configuration to environment-based configuration for connecting to your .NET backend.

## Environment Files

### Development (`src/environments/environment.ts`)
```
apiUrl: https://localhost:7293
apiBaseUrl: https://localhost:7293/api
signalRHubUrl: https://localhost:7293/hubs/importProgress
```

### Production (`src/environments/environment.prod.ts`)
Update these URLs to your production server when deploying.

## How to Run

### Option 1: Direct Connection (Recommended)
```bash
npm start
```
- Connects directly to your .NET API at `https://localhost:7293`
- No proxy needed

### Option 2: Using Proxy (Legacy)
```bash
npm start:proxy
```
- Uses the proxy.conf.json for request forwarding
- Only use if you have issues with direct connection

### Build for Production
```bash
npm run build:prod
```

## What Your .NET App Needs

### 1. Enable CORS (if needed)

If you get CORS errors, update your .NET Program.cs:

```csharp
var builder = WebApplicationBuilder.CreateBuilder(args);

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", builder =>
    {
        builder
            .WithOrigins("http://localhost:4200", "https://localhost:4200")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

// Use CORS
app.UseCors("AllowAngularDev");

// ... rest of configuration
```

### 2. Ensure HTTPS is Enabled

Angular will connect to `https://localhost:7293`. Make sure your .NET app is running with HTTPS.

### 3. SignalR Hub Must Be at `/hubs/importProgress`

The app expects the SignalR hub to be accessible at:
```
https://localhost:7293/hubs/importProgress
```

In your Program.cs, it should be configured like:
```csharp
app.MapHub<ImportProgressHub>("/hubs/importProgress");
```

## Services Using Environment Config

1. **AssetService** - Uses `environment.apiBaseUrl` for REST API calls
2. **SignalRService** - Uses `environment.signalRHubUrl` for real-time connections

## Environment Variable Customization

To change the API URL for different environments, edit:
- Development: `src/environments/environment.ts`
- Production: `src/environments/environment.prod.ts`

Then rebuild:
```bash
npm run build:prod  # Uses environment.prod.ts
npm start           # Uses environment.ts
```