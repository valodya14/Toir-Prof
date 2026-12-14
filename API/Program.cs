using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using API.Entities;
using API.Models;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connStr = builder.Configuration.GetConnectionString("RedDb")
    ?? "DataSource=localhost;Port=3050;Database=/db/rch2027.fdb;Username=sysdba;Password=1;Charset=UTF8;";

builder.Services.AddDbContext<DbRch2027FdbContext>(opt => opt.UseFirebird(connStr));
builder.Services.AddMemoryCache();

builder.Services.AddControllers()
    .AddJsonOptions(opt =>
    { 
        opt.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ИС \"ТОиР-Проф\" API", Version = "v1"});
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Введите токен в формате: Bearer {Ваш_JWT_токен}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer"}
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var jwtKey = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForToirProfChampionship2027_Min32Chars!");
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
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ToirProfApi",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ToirProfClients",
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey)
    };
});

builder.Services.AddAuthorization();


builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("api", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 100;
        opt.QueueLimit = 0;
    });
});

var app = builder.Build();

app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var status = HttpStatusCode.InternalServerError;
        var code = "INTERNAL_ERROR";
        var msg = "Внутрення ошибка сервера";

        var dbMsg = ex?.InnerException?.Message ?? ex.Message ?? "";
        if (ex is DbUpdateException || ex is FbException)
        {
            if (dbMsg.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
            {
                status = HttpStatusCode.Conflict;
                code = "DUPLICATE_ENTRY";
                msg = "Запись с таким уникальным значением уже существует";
            }
            else if (dbMsg.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
            {
                status = HttpStatusCode.Conflict;
                code = "FK_CONSTRAINT";
                msg = "Операция заблокирована из-за связанных записей";
            }
            else if (dbMsg.Contains("CHECK", StringComparison.OrdinalIgnoreCase))
            {
                status = HttpStatusCode.BadRequest;
                code = "VALIDATION_ERROR";
                msg = "Нарушено правило проверки данных или триггер БД";
            }
        }

        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse<object>.Fail(msg, code)));
    });
});

app.UseDefaultFiles();
app.UseStaticFiles();


app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "ТОиР-Проф API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers().RequireRateLimiting("api");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DbRch2027FdbContext>();
    var stubUsers = db.Users.Where(u => u.PasswordHash.StartsWith("$2a$11$rQ9w")).ToList();
    if (stubUsers.Count > 0)
    {
        var realHash = BCrypt.Net.BCrypt.HashPassword("Password123!");
        foreach (var u in stubUsers)
            u.PasswordHash = realHash;
        db.SaveChanges();
    }
}

app.Urls.Add("http://localhost:5224");

app.Run();