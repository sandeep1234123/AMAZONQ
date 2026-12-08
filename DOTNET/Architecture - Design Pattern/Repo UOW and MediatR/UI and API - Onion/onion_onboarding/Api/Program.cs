using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------
// 1. Add Controllers
// -----------------------------------------------
builder.Services.AddControllers();

// -----------------------------------------------
// 2. Database (PostgreSQL)
// -----------------------------------------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// -----------------------------------------------
// 3. Identity + Roles
// -----------------------------------------------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// -----------------------------------------------
// 4. JWT Authentication
// -----------------------------------------------
//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddJwtBearer(options =>
//    {
//        var key = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!);

//        options.TokenValidationParameters = new TokenValidationParameters
//        {
//            ValidateIssuer = true,
//            ValidateAudience = true,
//            ValidateLifetime = true,
//            ValidateIssuerSigningKey = true,

//            ValidIssuer = builder.Configuration["Jwt:Issuer"],
//            ValidAudience = builder.Configuration["Jwt:Audience"],
//            IssuerSigningKey = new SymmetricSecurityKey(key),

//            // ⭐ This is REQUIRED for [Authorize(Roles="Admin")] to work
//            RoleClaimType = ClaimTypes.Role,
//            NameClaimType = ClaimTypes.Name
//        };
//    });
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var key = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!);

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),

        RoleClaimType = ClaimTypes.Role,
        NameClaimType = ClaimTypes.Name
    };
});

// -----------------------------------------------
// 5. UnitOfWork + MediatR
// -----------------------------------------------
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddMediatR(typeof(Application.Commands.CreateConsumerCommand).Assembly);

// -----------------------------------------------
// 6. Swagger
// -----------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// -----------------------------------------------
// 7. CORS (Allow all for testing)
// -----------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// -----------------------------------------------
// 8. Apply DB Migration at startup
// -----------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        db.Database.Migrate();
        Console.WriteLine("✔ Database migration OK");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Migration failed: {ex.Message}");
    }
}

// -----------------------------------------------
// 9. Swagger UI
// -----------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// -----------------------------------------------
// 10. Middleware order matters!
// -----------------------------------------------
app.UseHttpsRedirection();
app.UseCors("AllowAll");

// ⚠ Authentication MUST come before Authorization
app.UseAuthentication();
app.UseAuthorization();

// Map Controllers
app.MapControllers();

// -----------------------------------------------
// 11. Seed Roles + Users Automatically
// -----------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    await SeedRolesAndUsers(userManager, roleManager);
}

app.Run();

// ---------------------------------------------------------------
// Helper function: Seed roles + initial users
// ---------------------------------------------------------------
static async Task SeedRolesAndUsers(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
{
    string[] roles = { "Admin", "Operation", "User" };

    // Create roles
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
            Console.WriteLine($"✔ Role created: {role}");
        }
    }

    // Default Users
    var users = new[]
    {
        new { Username = "Sandeep", Password = "Admin@123", Role = "Admin", FullName = "Sandeep Admin" },
        new { Username = "Operation", Password = "Operation@123", Role = "Operation", FullName = "Operation User" },
        new { Username = "User", Password = "User@123", Role = "User", FullName = "Regular User" }
    };

    foreach (var u in users)
    {
        var existing = await userManager.FindByNameAsync(u.Username);

        if (existing == null)
        {
            var user = new ApplicationUser
            {
                UserName = u.Username,
                FullName = u.FullName
            };

            var result = await userManager.CreateAsync(user, u.Password);

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, u.Role);
                Console.WriteLine($"✔ User created: {u.Username}");
            }
            else
            {
                Console.WriteLine($"❌ Failed {u.Username}: " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            Console.WriteLine($"ℹ User already exists: {u.Username}");
        }
    }
}
