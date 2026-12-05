using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TrailTrkr.Api.Data;

namespace TrailTrkr.Api.Identity;

/// <summary>
/// Registers ASP.NET Core Identity services and defines
/// authentication security and account management settings
/// for Trailtrkr.
/// </summary>
public static class IdentityConfiguration
{
    /// <summary>
    /// Registers Trailtrkr's Identity services and
    /// configures its account security policies.
    /// </summary>
    public static IServiceCollection ConfigureTrailtrkrIdentity(
        this IServiceCollection services)
    {
        // Register core ASP.NET Core Identity services
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        // Configure Identity security policies
        services.Configure<IdentityOptions>(options =>
        {
            // Password requirements
            options.Password.RequiredLength = 12;
            options.Password.RequiredUniqueChars = 4;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireDigit = false;
            options.Password.RequireNonAlphanumeric = false;

            // Account lockout requirements
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            // User account requirements
            options.User.RequireUniqueEmail = true;

            // Sign-in requirements
            options.SignIn.RequireConfirmedEmail = true;
            options.SignIn.RequireConfirmedAccount = true;
            options.SignIn.RequireConfirmedPhoneNumber = false;
        });

        // Data protection token expiration
        services.Configure<DataProtectionTokenProviderOptions>(
            options =>
            {
                options.TokenLifespan = TimeSpan.FromHours(1);
            });

        // Register the application role initializer
        services.AddScoped<RoleInitializer>();

        return services;
    }
}