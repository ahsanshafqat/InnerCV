using System.Net;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Infrastructure.Ai;
using InnerCV.Infrastructure.LinkedIn;
using InnerCV.Infrastructure.Persistence;
using InnerCV.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InnerCV.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<LinkedInProviderOptions>(configuration.GetSection(LinkedInProviderOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=innercv.db";

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddHttpClient("LinkedInPublic")
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                AllowAutoRedirect = true
            });
        services.AddHttpClient("GeminiApi");
        services.AddScoped<IAiCvImprover, GeminiCvImprover>();
        services.AddScoped<ILinkedInProfileProvider, SmartLinkedInProfileProvider>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();

        return services;
    }
}
