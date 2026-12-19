import { BarChart3, Check, LayoutTemplate, Palette, Save, ShieldCheck, Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import { Badge, Button, Card } from '../components/ui/UiPrimitives';
import { THEMES, useTheme, type ThemeId } from '../context/ThemeContext';
import type { AdminAnalytics, CvTemplate } from '../types/cv';

interface Props {
  onTemplatesChanged: () => Promise<void>;
  notify: (msg: string, type?: 'success' | 'error') => void;
}

export function AdminPage({ onTemplatesChanged, notify }: Props) {
  const { siteSettings, applyAdminSettings } = useTheme();
  const [selectedTheme, setSelectedTheme] = useState<ThemeId>(siteSettings.activeTheme as ThemeId);
  const [allowOverride, setAllowOverride] = useState(siteSettings.allowUserThemeOverride);
  const [siteName, setSiteName] = useState(siteSettings.siteName);
  const [savingTheme, setSavingTheme] = useState(false);

  const [templates, setTemplates] = useState<CvTemplate[]>([]);
  const [analytics, setAnalytics] = useState<AdminAnalytics | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setSelectedTheme(siteSettings.activeTheme as ThemeId);
    setAllowOverride(siteSettings.allowUserThemeOverride);
    setSiteName(siteSettings.siteName);
  }, [siteSettings]);

  const loadAdminData = async () => {
    setLoading(true);
    try {
      const [tpls, stats] = await Promise.all([api.adminGetTemplates(), api.adminGetAnalytics()]);
      setTemplates(tpls);
      setAnalytics(stats);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to load admin console.', 'error');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadAdminData();
  }, []);

  const handleSaveTheme = async () => {
    setSavingTheme(true);
    try {
      const updated = await api.adminUpdateTheme({
        activeTheme: selectedTheme,
        allowUserThemeOverride: allowOverride,
        siteName,
      });
      applyAdminSettings(updated);
      notify(`Global site theme updated to "${THEMES.find((t) => t.id === selectedTheme)?.name}".`);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to save theme.', 'error');
    } finally {
      setSavingTheme(false);
    }
  };

  const handleToggleTemplate = async (tpl: CvTemplate, patch: { isEnabled?: boolean; isDefault?: boolean }) => {
    try {
      await api.adminUpdateTemplate(tpl.id, {
        isEnabled: patch.isEnabled ?? tpl.isEnabled,
        isDefault: patch.isDefault ?? tpl.isDefault,
      });
      await loadAdminData();
      await onTemplatesChanged();
      notify(`Updated template "${tpl.name}".`);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to update template.', 'error');
    }
  };

  const categories: Array<'Light & Airy' | 'Bold Executive' | 'Dark'> = ['Light & Airy', 'Bold Executive', 'Dark'];

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
        <div>
          <div className="inline-flex items-center gap-1.5 text-xs font-semibold text-[var(--ic-primary)]">
            <ShieldCheck className="h-4 w-4" /> Administrator Console
          </div>
          <h1 className="text-2xl font-bold mt-0.5">Theme, Templates & Platform Controls</h1>
        </div>
      </div>

      {/* Analytics KPIs */}
      {analytics && (
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
          <Card className="p-4">
            <p className="text-xs font-medium text-[var(--ic-muted)] flex items-center gap-1.5">
              <Users className="h-3.5 w-3.5" /> Registered Users
            </p>
            <p className="text-2xl font-bold mt-1">{analytics.totalUsers}</p>
          </Card>
          <Card className="p-4">
            <p className="text-xs font-medium text-[var(--ic-muted)]">Total CVs Built</p>
            <p className="text-2xl font-bold mt-1">{analytics.totalCvs}</p>
          </Card>
          <Card className="p-4">
            <p className="text-xs font-medium text-[var(--ic-muted)]">Published Public CVs</p>
            <p className="text-2xl font-bold mt-1">{analytics.publicCvs}</p>
          </Card>
          <Card className="p-4">
            <p className="text-xs font-medium text-[var(--ic-muted)] flex items-center gap-1.5">
              <BarChart3 className="h-3.5 w-3.5" /> Avg. Private Score
            </p>
            <p className="text-2xl font-bold mt-1">{analytics.averagePrivateScore}/100</p>
          </Card>
        </div>
      )}

      {/* Global Theme Management */}
      <Card className="p-5 sm:p-6 space-y-5">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div>
            <h2 className="text-base font-bold flex items-center gap-2">
              <Palette className="h-4 w-4 text-[var(--ic-primary)]" /> Site Theme Control
            </h2>
            <p className="text-xs text-[var(--ic-muted)] mt-0.5">
              Pick the global theme applied across the entire website. Changes persist in the database for all visitors.
            </p>
          </div>
          <Button onClick={handleSaveTheme} disabled={savingTheme}>
            <Save className="h-4 w-4" /> {savingTheme ? 'Applying...' : 'Save Global Theme'}
          </Button>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-2 border-t border-[var(--ic-border)]">
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Site Brand Name</label>
            <input
              value={siteName}
              onChange={(e) => setSiteName(e.target.value)}
              className="w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-3 py-2 text-sm"
            />
          </div>
          <div className="flex items-end">
            <label className="inline-flex items-center gap-2.5 text-xs font-medium cursor-pointer pb-2">
              <input
                type="checkbox"
                checked={allowOverride}
                onChange={(e) => setAllowOverride(e.target.checked)}
                className="h-4 w-4 accent-[var(--ic-primary)]"
              />
              Allow signed-in users to temporarily pick a personal theme override
            </label>
          </div>
        </div>

        <div className="space-y-5">
          {categories.map((cat) => (
            <div key={cat} className="space-y-2.5">
              <h3 className="text-xs font-bold uppercase tracking-wider text-[var(--ic-muted)]">{cat}</h3>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
                {THEMES.filter((t) => t.category === cat).map((theme) => {
                  const isSelected = selectedTheme === theme.id;
                  return (
                    <button
                      key={theme.id}
                      type="button"
                      onClick={() => {
                        setSelectedTheme(theme.id);
                        document.documentElement.setAttribute('data-theme', theme.id);
                      }}
                      className={`text-left rounded-xl border p-3.5 transition cursor-pointer ${
                        isSelected
                          ? 'border-[var(--ic-primary)] ring-2 ring-[var(--ic-primary)] bg-[var(--ic-surface-alt)]'
                          : 'border-[var(--ic-border)] bg-[var(--ic-surface)] hover:bg-[var(--ic-surface-alt)]'
                      }`}
                    >
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-bold text-sm">{theme.name}</span>
                        {isSelected && (
                          <span className="rounded-full bg-[var(--ic-primary)] text-[var(--ic-primary-text)] p-0.5">
                            <Check className="h-3.5 w-3.5" />
                          </span>
                        )}
                      </div>
                      <p className="text-xs text-[var(--ic-muted)] mt-1">{theme.description}</p>
                      <div className="flex items-center gap-1.5 mt-3">
                        <span className="h-5 w-8 rounded border border-slate-300" style={{ background: theme.swatches.nav }} title="Nav" />
                        <span className="h-5 w-8 rounded" style={{ background: theme.swatches.primary }} title="Primary" />
                        <span className="h-5 w-8 rounded border border-slate-300" style={{ background: theme.swatches.canvas }} title="Canvas" />
                        <span className="h-5 w-8 rounded border border-slate-300" style={{ background: theme.swatches.panel }} title="Panel" />
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>
          ))}
        </div>
      </Card>

      {/* CV Template Management */}
      <Card className="p-5 sm:p-6 space-y-4">
        <h2 className="text-base font-bold flex items-center gap-2">
          <LayoutTemplate className="h-4 w-4 text-[var(--ic-primary)]" /> CV Templates
        </h2>
        {loading ? (
          <p className="text-xs text-[var(--ic-muted)]">Loading templates...</p>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            {templates.map((tpl) => (
              <div
                key={tpl.id}
                className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-4 flex flex-col justify-between gap-3"
              >
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="h-3 w-3 rounded-full" style={{ backgroundColor: tpl.accentColor }} />
                      <h3 className="font-bold text-sm">{tpl.name}</h3>
                    </div>
                    <p className="text-xs text-[var(--ic-muted)] mt-1">{tpl.description}</p>
                  </div>
                  {tpl.isDefault && <Badge tone="primary">Default</Badge>}
                </div>

                <div className="flex items-center gap-2 pt-2 border-t border-[var(--ic-border)]">
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => handleToggleTemplate(tpl, { isEnabled: !tpl.isEnabled })}
                  >
                    {tpl.isEnabled ? 'Disable' : 'Enable'}
                  </Button>
                  {!tpl.isDefault && (
                    <Button
                      size="sm"
                      variant="ghost"
                      onClick={() => handleToggleTemplate(tpl, { isDefault: true, isEnabled: true })}
                    >
                      Set as Default
                    </Button>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </Card>
    </div>
  );
}
