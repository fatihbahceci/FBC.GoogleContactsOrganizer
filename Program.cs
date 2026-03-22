using FBC.GoogleContactsOrganizer.Data;
using FBC.GoogleContactsOrganizer.Data.Repositories;
using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);

// Windows Service support
builder.Host.UseWindowsService();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// Database — path from appsettings.json with relative path support
var dbRelativePath = builder.Configuration["Database:Path"] ?? "./Database/FBC.GoogleContactsOrganizer.db";
var dbPath = ResolvePath(dbRelativePath);
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

// Bulk progress tracking
builder.Services.AddSingleton<FBC.GoogleContactsOrganizer.Services.BulkProgressService>();

// Repositories
builder.Services.AddScoped<SettingRepository>();
builder.Services.AddScoped<ViewPreferenceRepository>();
builder.Services.AddScoped<CachedContactRepository>();

// Services
builder.Services.AddScoped<GoogleAuthService>();
builder.Services.AddScoped<GooglePeopleService>();

// FBC.Mediator
builder.Services.AddMediator(typeof(Program).Assembly);

// JSON camelCase
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

var app = builder.Build();

// Auto-create / migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // EnsureCreated only works on a brand-new DB.
    // For existing DBs with missing tables, we create them manually.
    db.Database.EnsureCreated();

    // Ensure CachedContacts table exists (added after initial schema)
    try
    {
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS ""CachedContacts"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_CachedContacts"" PRIMARY KEY AUTOINCREMENT,
                ""ResourceName"" TEXT NOT NULL DEFAULT '',
                ""JsonData"" TEXT NOT NULL DEFAULT '',
                ""FetchedAt"" TEXT NOT NULL DEFAULT '0001-01-01 00:00:00'
            )");
        db.Database.ExecuteSqlRaw(@"
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_CachedContacts_ResourceName""
            ON ""CachedContacts"" (""ResourceName"")");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Table check: {ex.Message}");
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.UseStaticFiles();

// FBC.Mediator endpoints
app.UseMediatorEndpoints();

// Fallback to index.html for SPA
app.MapFallbackToFile("index.html");

app.Run();

// Resolve relative paths to absolute based on AppContext.BaseDirectory
static string ResolvePath(string path)
{
    if (Path.IsPathRooted(path))
        return path;
    return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
}
