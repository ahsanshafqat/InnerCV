namespace InnerCV.Domain.Constants;

public static class SiteSettingKeys
{
    public const string ActiveTheme = "active_theme";
    public const string AllowUserThemeOverride = "allow_user_theme_override";
    public const string SiteName = "site_name";
    public const string GeminiAiEnabled = "gemini_ai_enabled";
    public const string GeminiApiKey = "gemini_api_key";
    public const string GeminiModel = "gemini_model";
}

public static class ThemeIds
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "clean-sky",
        "mint-fresh",
        "classic-slate",
        "lavender-mist",
        "warm-sand",
        "indigo-executive",
        "emerald-charcoal",
        "ocean-teal",
        "dark-pro"
    };

    public const string Default = "clean-sky";
}
