using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Persistence;

namespace ProductApp.Infrastructure.Services;

public class DataSeedingService
{
    private readonly ProductAppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public DataSeedingService(ProductAppDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task SeedDataAsync()
    {
        Console.WriteLine("🌱 Starting Database Seeding...");
        Console.WriteLine("═══════════════════════════════════════");

        // Seed Roles
        if (!await _context.Roles.AnyAsync())
        {
            Console.WriteLine("👥 Creating Default Roles:");
            var roles = new[]
            {
                new Role { Name = "Admin", Description = "System administrator with full access" },
                new Role { Name = "User", Description = "Regular user with limited access" }
            };
            _context.Roles.AddRange(roles);
            await _context.SaveChangesAsync();
            Console.WriteLine("   ✅ Admin Role Created");
            Console.WriteLine("   ✅ User Role Created");
        }
        else
        {
            Console.WriteLine("👥 Roles already exist - skipping");
        }

        // Seed Admin User
        if (!await _context.Users.AnyAsync())
        {
            Console.WriteLine("\n🔐 Creating Default Admin User:");
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@example.com",
                IsActive = true
            };
            adminUser.PasswordHash = _passwordHasher.HashPassword(adminUser, "admin@123");
            _context.Users.Add(adminUser);
            await _context.SaveChangesAsync();
            Console.WriteLine("   ✅ Username: admin");
            Console.WriteLine("   ✅ Password: admin@123");
            Console.WriteLine("   ✅ Email: admin@example.com");

            // Assign Admin Role
            var adminRole = await _context.Roles.FirstAsync(r => r.Name == "Admin");
            _context.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });
            await _context.SaveChangesAsync();
            Console.WriteLine("   ✅ Admin Role Assigned");
        }
        else
        {
            Console.WriteLine("\n🔐 Admin user already exists - skipping");
        }

        // Seed Sample Products
        if (!await _context.Products.AnyAsync())
        {
            Console.WriteLine("\n📦 Creating Sample Products:");
            var products = new[]
            {
                new Product { Name = "MacBook Pro 16\"", Description = "Apple MacBook Pro with M3 chip", Price = 2499.99m, ImageUrl = "https://picsum.photos/400/300?random=1" },
                new Product { Name = "iPhone 15 Pro", Description = "Latest iPhone with titanium design", Price = 999.99m, ImageUrl = "https://picsum.photos/400/300?random=2" },
                new Product { Name = "iPad Air", Description = "Powerful tablet for creativity", Price = 599.99m, ImageUrl = "https://picsum.photos/400/300?random=3" },
                new Product { Name = "Samsung Galaxy S24", Description = "Android flagship with AI features", Price = 899.99m, ImageUrl = "https://picsum.photos/400/300?random=4" },
                new Product { Name = "Dell XPS 13", Description = "Ultra-thin laptop with Intel i7", Price = 1299.99m, ImageUrl = "https://picsum.photos/400/300?random=5" }
            };
            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();
            Console.WriteLine("   ✅ MacBook Pro 16\" - $2,499.99");
            Console.WriteLine("   ✅ iPhone 15 Pro - $999.99");
            Console.WriteLine("   ✅ iPad Air - $599.99");
            Console.WriteLine("   ✅ Samsung Galaxy S24 - $899.99");
            Console.WriteLine("   ✅ Dell XPS 13 - $1,299.99");
        }
        else
        {
            Console.WriteLine("\n📦 Products already exist - skipping");
        }

        // Seed App Version
        if (!await _context.AppVersions.AnyAsync())
        {
            Console.WriteLine("\n🚀 Creating App Version:");
            var version = new AppVersion
            {
                Version = "1.0.1",
                ReleaseNotes = "Initial release with complete API functionality",
                IsActive = true
            };
            _context.AppVersions.Add(version);
            await _context.SaveChangesAsync();
            Console.WriteLine("   ✅ Version: 1.0.1");
            Console.WriteLine("   ✅ Status: Active");
        }
        else
        {
            Console.WriteLine("\n🚀 App version already exists - skipping");
        }

        Console.WriteLine("\n═══════════════════════════════════════");
        Console.WriteLine("🎉 Database Seeding Completed Successfully!");
        Console.WriteLine("\n📋 Quick Start:");
        Console.WriteLine("   🌐 API: https://localhost:7092");
        Console.WriteLine("   📚 Swagger: https://localhost:7092/swagger");
        Console.WriteLine("   🔑 Login: admin / admin@123");
        Console.WriteLine("\n🧪 Test Commands:");
        Console.WriteLine("   # Get Token");
        Console.WriteLine("   TOKEN=$(curl -s -X POST \"https://localhost:7092/api/v1/auth/login\" \\");
        Console.WriteLine("     -H \"Content-Type: application/json\" \\");
        Console.WriteLine("     -d '{\"username\": \"admin\", \"password\": \"admin@123\"}' | jq -r '.token')");
        Console.WriteLine("\n   # Get Products");
        Console.WriteLine("   curl -X GET \"https://localhost:7092/api/v1/products\"");
        Console.WriteLine("\n   # Get Users (Admin)");
        Console.WriteLine("   curl -X GET \"https://localhost:7092/api/users\" -H \"Authorization: Bearer $TOKEN\"");
        Console.WriteLine("═══════════════════════════════════════\n");
    }
}