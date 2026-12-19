import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api } from '../api/client';
import type { PublicThemeSettings } from '../types/cv';

export type ThemeId =
  | 'clean-sky'
  | 'mint-fresh'
  | 'classic-slate'
  | 'lavender-mist'
  | 'warm-sand'
  | 'indigo-executive'
  | 'emerald-charcoal'
  | 'ocean-teal'
  | 'dark-pro';

export interface ThemeDefinition {
  id: ThemeId;
  name: string;
  category: 'Light & Airy' | 'Bold Executive' | 'Dark';
  description: string;
  swatches: { nav: string; primary: string; canvas: string; panel: string };
}

export const THEMES: readonly ThemeDefinition[] = [
  {
    id: 'clean-sky',
    name: 'Clean Sky',
    category: 'Light & Airy',
    description: 'Crisp white chrome with airy sky-blue accents.',
    swatches: { nav: '#ffffff', primary: '#0284c7', canvas: '#f4f7fb', panel: '#e8f4fd' },
  },
  {
    id: 'mint-fresh',
    name: 'Mint Fresh',
    category: 'Light & Airy',
    description: 'Clean white header paired with refreshing teal actions.',
    swatches: { nav: '#ffffff', primary: '#0d9488', canvas: '#f2f9f7', panel: '#e4faf5' },
  },
  {
    id: 'classic-slate',
    name: 'Minimalist Slate',
    category: 'Light & Airy',
    description: 'Calm monochrome slate workspace with sharp contrast.',
    swatches: { nav: '#ffffff', primary: '#334155', canvas: '#f1f5f9', panel: '#e8eef5' },
  },
  {
    id: 'lavender-mist',
    name: 'Lavender Mist',
    category: 'Light & Airy',
    description: 'Soft violet canvas and modern indigo-violet buttons.',
    swatches: { nav: '#ffffff', primary: '#6d28d9', canvas: '#f6f4ff', panel: '#efeaff' },
  },
  {
    id: 'warm-sand',
    name: 'Warm Ivory & Terracotta',
    category: 'Light & Airy',
    description: 'Warm alabaster tones with refined terracotta accents.',
    swatches: { nav: '#fffdf9', primary: '#c2410c', canvas: '#faf7f2', panel: '#fef1e6' },
  },
  {
    id: 'indigo-executive',
    name: 'Indigo Executive',
    category: 'Bold Executive',
    description: 'Deep midnight-indigo navigation bar with vivid indigo controls.',
    swatches: { nav: '#1e1b4b', primary: '#4338ca', canvas: '#eef2ff', panel: '#e0e7ff' },
  },
  {
    id: 'emerald-charcoal',
    name: 'Emerald & Charcoal',
    category: 'Bold Executive',
    description: 'Charcoal header paired with confident emerald accents.',
    swatches: { nav: '#111827', primary: '#047857', canvas: '#f0fdf7', panel: '#d1fae5' },
  },
  {
    id: 'ocean-teal',
    name: 'Ocean Teal & Slate',
    category: 'Bold Executive',
    description: 'Deep slate navigation bar with strong ocean-teal accents.',
    swatches: { nav: '#0f172a', primary: '#0f766e', canvas: '#f0f9fa', panel: '#ccfbf1' },
  },
  {
    id: 'dark-pro',
    name: 'Dark Pro',
    category: 'Dark',
    description: 'Low-glare dark workspace with luminous sky accents.',
    swatches: { nav: '#090e1a', primary: '#38bdf8', canvas: '#0b1120', panel: '#172033' },
  },
];

interface ThemeContextValue {
  siteSettings: PublicThemeSettings;
  effectiveTheme: ThemeId;
  userOverride: ThemeId | null;
  setUserOverride: (theme: ThemeId | null) => void;
  refreshSiteTheme: () => Promise<void>;
  applyAdminSettings: (next: PublicThemeSettings) => void;
}

const ThemeContext = createContext<ThemeContextValue | null>(null);
const USER_OVERRIDE_KEY = 'innercv_user_theme';

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [siteSettings, setSiteSettings] = useState<PublicThemeSettings>({
    activeTheme: 'clean-sky',
    allowUserThemeOverride: true,
    siteName: 'InnerCV',
  });

  const [userOverride, setUserOverrideState] = useState<ThemeId | null>(() => {
    const saved = localStorage.getItem(USER_OVERRIDE_KEY) as ThemeId | null;
    return saved && THEMES.some((t) => t.id === saved) ? saved : null;
  });

  const refreshSiteTheme = useCallback(async () => {
    try {
      const settings = await api.getThemeSettings();
      setSiteSettings(settings);
    } catch {
      // keep default theme if API is offline during boot
    }
  }, []);

  useEffect(() => {
    void refreshSiteTheme();
  }, [refreshSiteTheme]);

  const setUserOverride = useCallback((theme: ThemeId | null) => {
    setUserOverrideState(theme);
    if (theme) localStorage.setItem(USER_OVERRIDE_KEY, theme);
    else localStorage.removeItem(USER_OVERRIDE_KEY);
  }, []);

  const applyAdminSettings = useCallback((next: PublicThemeSettings) => {
    setSiteSettings(next);
    if (!next.allowUserThemeOverride) {
      setUserOverrideState(null);
      localStorage.removeItem(USER_OVERRIDE_KEY);
    }
  }, []);

  const effectiveTheme = useMemo<ThemeId>(() => {
    if (siteSettings.allowUserThemeOverride && userOverride) {
      return userOverride;
    }
    const adminTheme = siteSettings.activeTheme as ThemeId;
    return THEMES.some((t) => t.id === adminTheme) ? adminTheme : 'clean-sky';
  }, [siteSettings, userOverride]);

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', effectiveTheme);
    document.title = `${siteSettings.siteName} — Online CV Builder & Private Rating`;
  }, [effectiveTheme, siteSettings.siteName]);

  return (
    <ThemeContext.Provider
      value={{
        siteSettings,
        effectiveTheme,
        userOverride,
        setUserOverride,
        refreshSiteTheme,
        applyAdminSettings,
      }}
    >
      {children}
    </ThemeContext.Provider>
  );
}

export function useTheme() {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error('useTheme must be used within ThemeProvider');
  return ctx;
}
