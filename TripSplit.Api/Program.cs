using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TripSplit.Api.Hubs;
using TripSplit.Service.Data;
using TripSplit.Service.Interfaces;
using TripSplit.Service.Services;

var builder = WebApplication.CreateBuilder(args);

// Fail at boot with a readable message rather than deep inside a request.
foreach (var (key, hint) in new[]
{
    ("ConnectionStrings:Default", "ConnectionStrings__Default"),
    ("Jwt:Key", "Jwt__Key"),
})
{
    if (string.IsNullOrWhiteSpace(builder.Configuration[key]))
        throw new InvalidOperationException(
            $"Missing configuration '{key}'. Set the environment variable '{hint}', " +
            "or add it to appsettings.Development.json when running locally.");
}

if (builder.Configuration["Jwt:Key"]!.Length < 32)
    throw new InvalidOperationException("'Jwt:Key' must be at least 32 characters — it signs every access token.");

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddHttpClient();
// Stripe webhook needs raw body — disable input formatting for that route
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(x => x.BufferBody = true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Auth
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITripService, TripService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ISettlementService, SettlementService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton<IDocumentStorage, FileDocumentStorage>();
builder.Services.AddScoped<IPushNotificationService, WebPushNotificationService>();
builder.Services.AddSingleton<TripPresenceTracker>();
builder.Services.AddScoped<IActivityProposalService, ActivityProposalService>();

// JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
        // SignalR trimite token-ul prin query string pentru WebSockets
        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

// Allowed origins come from config so the deployed front end can be added
// without a code change: Cors__Origins__0, Cors__Origins__1, …
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
if (corsOrigins is null || corsOrigins.Length == 0)
{
    var frontend = builder.Configuration["Frontend:BaseUrl"];
    corsOrigins = string.IsNullOrWhiteSpace(frontend)
        ? new[] { "http://localhost:5173" }
        : new[] { frontend };
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var app = builder.Build();

// Apply pending migrations on boot — the deploy target has no shell to run
// `dotnet ef database update` from.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Swagger stays on in development only; a public API should not advertise itself.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

// Lets the platform check the service is up without hitting the database.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();