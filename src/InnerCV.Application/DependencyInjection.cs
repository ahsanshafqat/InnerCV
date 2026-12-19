using FluentValidation;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Evaluation;
using InnerCV.Application.Features.Auth;
using InnerCV.Application.Features.Cvs;
using InnerCV.Application.Features.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace InnerCV.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Strategy pattern: modular CV evaluation rules
        services.AddScoped<ICvEvaluationRule, ContactAndCompletenessRule>();
        services.AddScoped<ICvEvaluationRule, SummaryAndHeadlineRule>();
        services.AddScoped<ICvEvaluationRule, ExperienceAndImpactRule>();
        services.AddScoped<ICvEvaluationRule, SkillsAndAtsKeywordsRule>();
        services.AddScoped<ICvEvaluationRule, EducationAndCredentialsRule>();
        services.AddScoped<ICvEvaluationRule, ClarityAndFormattingRule>();
        services.AddScoped<ICvEvaluationEngine, CvEvaluationEngine>();
        services.AddScoped<ICvAutoFixService, CvAutoFixService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICvService, CvService>();
        services.AddScoped<ISiteSettingsService, SiteSettingsService>();

        return services;
    }
}
