using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Auth Service", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
});

// Add Entity Framework
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseNpgsql("Host=localhost;Port=5432;Database=SagaDemoDb;Username=postgres;Password=root"));

// Add JWT Authentication
var jwtKey = "SagaArchitectureSecretKeyForJWTTokenGeneration2024!@#$%";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "SagaAuthService",
            ValidAudience = "SagaClients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Auto-create database and seed users
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    try
    {
        await context.Database.EnsureCreatedAsync();
        await SeedUsers(context);
        Console.WriteLine("✅ Auth Database and users created successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Auth Database creation error: {ex.Message}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Auth endpoints
app.MapPost("/api/auth/login", async (AuthDbContext context, LoginRequest request) =>
{
    var user = await context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
    
    if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
    {
        return Results.Unauthorized();
    }

    var token = GenerateJwtToken(user, jwtKey);
    
    return Results.Ok(new LoginResponse
    {
        Token = token,
        Username = user.Username,
        Role = user.Role,
        Email = user.Email,
        ExpiresAt = DateTime.UtcNow.AddHours(1)
    });
});

app.MapPost("/api/auth/register", async (AuthDbContext context, RegisterRequest request) =>
{
    if (await context.Users.AnyAsync(u => u.Username == request.Username))
    {
        return Results.BadRequest("Username already exists");
    }

    if (await context.Users.AnyAsync(u => u.Email == request.Email))
    {
        return Results.BadRequest("Email already exists");
    }

    var user = new User
    {
        Id = Guid.NewGuid(),
        Username = request.Username,
        Email = request.Email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
        Role = "User", // Default role
        CreatedAt = DateTime.UtcNow,
        IsActive = true
    };

    context.Users.Add(user);
    await context.SaveChangesAsync();

    return Results.Ok(new { Message = "User registered successfully", UserId = user.Id });
});

app.MapGet("/api/auth/validate", [Authorize] (ClaimsPrincipal user) =>
{
    var username = user.FindFirst(ClaimTypes.Name)?.Value;
    var role = user.FindFirst(ClaimTypes.Role)?.Value;
    
    return Results.Ok(new { Valid = true, Username = username, Role = role });
});

app.MapGet("/api/auth/users", [Authorize(Roles = "Admin")] async (AuthDbContext context) =>
{
    var users = await context.Users
        .Select(u => new
        {
            u.Id,
            u.Username,
            u.Email,
            u.Role,
            u.CreatedAt,
            u.IsActive
        })
        .ToListAsync();
    
    return Results.Ok(users);
});

app.MapGet("/api/auth/profile", [Authorize] async (AuthDbContext context, ClaimsPrincipal user) =>
{
    var username = user.FindFirst(ClaimTypes.Name)?.Value;
    var userProfile = await context.Users
        .Where(u => u.Username == username)
        .Select(u => new
        {
            u.Id,
            u.Username,
            u.Email,
            u.Role,
            u.CreatedAt
        })
        .FirstOrDefaultAsync();
    
    return userProfile != null ? Results.Ok(userProfile) : Results.NotFound();
});

// Kill any existing process on port 7005
try
{
    var processes = Process.GetProcessesByName("AuthService");
    foreach (var process in processes)
    {
        process.Kill();
        process.WaitForExit();
    }
}
catch { }

Console.WriteLine("🔐 Auth Service running at https://localhost:7005");
Console.WriteLine("📊 Swagger UI: https://localhost:7005/swagger");
Console.WriteLine("👤 Default Users:");
Console.WriteLine("   Admin: admin/admin123");
Console.WriteLine("   User:  user/user123");

app.Run("https://localhost:7005");

static string GenerateJwtToken(User user, string jwtKey)
{
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.ASCII.GetBytes(jwtKey);
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        }),
        Expires = DateTime.UtcNow.AddHours(1),
        Issuer = "SagaAuthService",
        Audience = "SagaClients",
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
    };
    
    var token = tokenHandler.CreateToken(tokenDescriptor);
    return tokenHandler.WriteToken(token);
}

static async Task SeedUsers(AuthDbContext context)
{
    if (await context.Users.AnyAsync()) return;

    var users = new[]
    {
        new User
        {
            Id = Guid.NewGuid(),
            Username = "admin",
            Email = "admin@saga.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
            Role = "Admin",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        },
        new User
        {
            Id = Guid.NewGuid(),
            Username = "user",
            Email = "user@saga.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("user123"),
            Role = "User",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        }
    };

    context.Users.AddRange(users);
    await context.SaveChangesAsync();
    Console.WriteLine("✅ Default users seeded: admin/admin123, user/user123");
}

// Database Context
public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }
    
    public DbSet<User> Users { get; set; } = null!;
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Username).IsUnique();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Username).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(255).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(20).IsRequired();
        });
    }
}

// Models
public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}

public record LoginRequest(string Username, string Password);
public record RegisterRequest(string Username, string Email, string Password);

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}