using Diagnostics.Services;
using Microsoft.EntityFrameworkCore;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Infrastructure.Repositories;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi.Models;
using Diagnostics.Shared.AuthDto;
using System.Text.Encodings.Web;


var builder = WebApplication.CreateBuilder(args);

// Цалкам забараняем запіс логаў ChangeTracking (ніжэй за ўзровень Warning) ва ўсе часопісы
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.ChangeTracking", LogLevel.Warning);

// 1. Рэгіструем моцна тыпізаваныя налады JwtOptions з appsettings.json
// 1. Рэгіструем моцна тыпізаваныя налады JwtOptions з appsettings.json
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));

// 2. Рэгіструем сам генератар токенаў у DI-кантэйнеры
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

// =========================================================================
// НАЛАДА ДЛЯ ЛАКАЛЬНАГА ЗАПУСКУ: Сервер заўсёды слухае порт 5123 на localhost
// =========================================================================
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5123);
});

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Diagnostics.Services.PatientManagementService>();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Diagnostics API", Version = "v1" });

    // Вызначаем схему бяспекі (JWT Bearer)
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Увядзіце ваш JWT токен. Прыклад: 'eyJhbGciOi...'"
    });

    // Робім яе абавязковай для выкарыстання ў запытах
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
});

// Рэгіструем кантэкст лакальнай базы дадзеных SQLite
builder.Services.AddDbContext<DiagnosticsContext>(options =>
    options.UseSqlite("Data Source=Diagnostics.db"));

// Рэгіструем інтэлектуальны сэрвіс СППР на бэкендзе
builder.Services.AddScoped<Diagnostics.Services.ServerDiagnosticService>();
builder.Services.AddScoped<TestEvaluationService>();


// Рэгіструем сэрвіс аўтарызацыі ў сістэме Dependency Injection
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

var jwtSection = builder.Configuration.GetSection("JwtOptions");
var secretKey = jwtSection["SecretKey"];

if (string.IsNullOrEmpty(secretKey) || secretKey.Length < 32)
{
    throw new InvalidOperationException("JWT SecretKey is missing or too short in appsettings.json");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSection["Issuer"] ?? "DiagnosticsServer",     // Таксама бярэм з канфігурацыі
        ValidAudience = jwtSection["Audience"] ?? "DiagnosticsWpfClient", // Таксама бярэм з канфігурацыі
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)) // Цяпер яны супадаюць з генератарам токенаў!
    };
});

var app = builder.Build();
app.Use(async (context, next) =>
{
    var endpoint = context.GetEndpoint() as RouteEndpoint;
    Console.WriteLine($"[REQUEST] {context.Request.Method} {context.Request.Path}");
    Console.WriteLine($"[ENDPOINT] {endpoint?.DisplayName ?? "No endpoint"}");
    await next();
});

// =========================================================================
// ЗМЕНА: Дазваляем Swagger працаваць у Release-рэжыме на чужых камп'ютарах
// =========================================================================
app.UseSwagger();
app.UseSwaggerUI();

// ВАЖНА: Выдалена ці заплямлена рэдырэкт на HTTPS, бо кліент працуе праз HTTP
// app.UseHttpsRedirection(); 

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
});

app.MapControllers();

app.Run();
