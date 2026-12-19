import {
  FileCheck2,
  FolderKanban,
  LogIn,
  LogOut,
  Menu,
  Palette,
  ShieldCheck,
  Sparkles,
  X,
} from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { api } from './api/client';
import { Button } from './components/ui/UiPrimitives';
import { AuthProvider, useAuth } from './context/AuthContext';
import { THEMES, ThemeProvider, useTheme, type ThemeId } from './context/ThemeContext';
import { AdminPage } from './pages/AdminPage';
import { AuthModal } from './pages/AuthModal';
import { DashboardPage } from './pages/DashboardPage';
import { PublicCvPage } from './pages/PublicCvPage';
import { StudioPage } from './pages/StudioPage';
import type { CvTemplate, OwnerCvDetailResponse } from './types/cv';

type RouteState =
  | { view: 'studio' }
  | { view: 'dashboard' }
  | { view: 'admin' }
  | { view: 'public'; slug: string };

function parseRoute(pathname: string): RouteState {
  if (pathname.startsWith('/cv/')) {
    const slug = decodeURIComponent(pathname.slice(4)).replace(/\/+$/, '');
    if (slug) return { view: 'public', slug };
  }
  if (pathname === '/dashboard') return { view: 'dashboard' };
  if (pathname === '/admin') return { view: 'admin' };
  return { view: 'studio' };
}

const FALLBACK_TEMPLATES: CvTemplate[] = [
  { id: 'local-1', key: 'executive-classic', name: 'Executive Classic', description: 'Timeless single-column layout tailored for senior roles and strict ATS scanners.', accentColor: '#0f172a', isEnabled: true, isDefault: true, sortOrder: 1 },
  { id: 'local-2', key: 'modern-split', name: 'Modern Split', description: 'Two-column sidebar layout pairing skills & credentials alongside career timeline.', accentColor: '#0284c7', isEnabled: true, isDefault: false, sortOrder: 2 },
  { id: 'local-3', key: 'navy-cascade', name: 'Navy Cascade', description: 'Deep navy (#00315C) left sidebar with framed section bands and crisp white career column.', accentColor: '#00315c', isEnabled: true, isDefault: false, sortOrder: 3 },
  { id: 'local-4', key: 'navy-mirror', name: 'Navy Right Sidebar', description: 'Wide experience-first main column on the left with a deep navy right info & skills rail.', accentColor: '#003d73', isEnabled: true, isDefault: false, sortOrder: 4 },
  { id: 'local-5', key: 'charcoal-mist', name: 'Charcoal & Mist', description: 'Bold charcoal (#373D48) full-width banner header over a soft mist-gray sidebar.', accentColor: '#373d48', isEnabled: true, isDefault: false, sortOrder: 5 },
  { id: 'local-6', key: 'timeline-pro', name: 'Charcoal Timeline', description: 'Charcoal executive header paired with a vertical timeline rail and circular section icons.', accentColor: '#373d48', isEnabled: true, isDefault: false, sortOrder: 6 },
  { id: 'local-7', key: 'chrono-navy', name: 'Chronological Rail', description: 'Royal navy (#002E58) layout with a clean left date column aligned beside each role & degree.', accentColor: '#002e58', isEnabled: true, isDefault: false, sortOrder: 7 },
  { id: 'local-8', key: 'georgia-serif', name: 'Georgia Serif', description: 'Classic Georgia serif typography, refined charcoal ink, and balanced two-column skills.', accentColor: '#252932', isEnabled: true, isDefault: false, sortOrder: 8 },
  { id: 'local-9', key: 'corporate-blue', name: 'Corporate Blue Split', description: 'Balanced 50/50 executive header with corporate blue (#003D73) section rules and skills grid.', accentColor: '#003d73', isEnabled: true, isDefault: false, sortOrder: 9 },
  { id: 'local-10', key: 'minimal-editorial', name: 'Minimalist Editorial', description: 'Clean typographic hierarchy with generous whitespace for product, design & leadership.', accentColor: '#0d9488', isEnabled: true, isDefault: false, sortOrder: 10 },
  { id: 'local-11', key: 'tech-grid', name: 'Tech Grid', description: 'Engineering-first structure spotlighting technical stack, projects, and measurable outcomes.', accentColor: '#4338ca', isEnabled: true, isDefault: false, sortOrder: 11 },
];

function InnerApp() {
  const { user, isAdmin, logout } = useAuth();
  const { siteSettings, effectiveTheme, setUserOverride } = useTheme();

  const [route, setRoute] = useState<RouteState>(() => parseRoute(window.location.pathname));
  const [templates, setTemplates] = useState<CvTemplate[]>(FALLBACK_TEMPLATES);
  const [templatesLoadedFromApi, setTemplatesLoadedFromApi] = useState(false);
  const [loadedCv, setLoadedCv] = useState<OwnerCvDetailResponse | null>(null);
  const [showAuth, setShowAuth] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [toast, setToast] = useState<{ msg: string; type: 'success' | 'error' } | null>(null);

  const notify = useCallback((msg: string, type: 'success' | 'error' = 'success') => {
    setToast({ msg, type });
  }, []);

  useEffect(() => {
    if (!toast) return;
    const id = setTimeout(() => setToast(null), 3500);
    return () => clearTimeout(id);
  }, [toast]);

  const navigate = useCallback((path: string) => {
    window.history.pushState({}, '', path);
    setRoute(parseRoute(path));
    setMobileMenuOpen(false);
  }, []);

  useEffect(() => {
    const onPop = () => setRoute(parseRoute(window.location.pathname));
    window.addEventListener('popstate', onPop);
    return () => window.removeEventListener('popstate', onPop);
  }, []);

  const loadTemplates = useCallback(async () => {
    try {
      const list = await api.getTemplates();
      if (Array.isArray(list) && list.length > 0) {
        setTemplates(list);
        setTemplatesLoadedFromApi(true);
      }
    } catch {
      // Keep fallback templates visible; effect below retries until API responds
    }
  }, []);

  useEffect(() => {
    void loadTemplates();
  }, [loadTemplates]);

  useEffect(() => {
    if (templatesLoadedFromApi) return;
    const retry = setInterval(() => {
      void loadTemplates();
    }, 2500);
    return () => clearInterval(retry);
  }, [templatesLoadedFromApi, loadTemplates]);

  return (
    <div className="min-h-screen flex flex-col">
      {/* Responsive Top Navigation Bar */}
      <header
        className="no-print sticky top-0 z-40 border-b backdrop-blur-md"
        style={{
          backgroundColor: 'var(--ic-nav-bg)',
          color: 'var(--ic-nav-text)',
          borderColor: 'var(--ic-nav-border)',
        }}
      >
        <div className="max-w-7xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between gap-4">
          <button
            type="button"
            onClick={() => navigate('/')}
            className="flex items-center gap-2.5 font-bold text-lg tracking-tight cursor-pointer"
          >
            <span className="inline-flex h-9 w-9 items-center justify-center rounded-xl bg-[var(--ic-primary)] text-[var(--ic-primary-text)] shadow-sm">
              <FileCheck2 className="h-5 w-5" />
            </span>
            <span>{siteSettings.siteName}</span>
          </button>

          {/* Desktop Nav Links */}
          <nav className="hidden md:flex items-center gap-1">
            <button
              type="button"
              onClick={() => navigate('/')}
              className={`inline-flex items-center gap-1.5 rounded-lg px-3 py-2 text-sm font-medium transition cursor-pointer ${
                route.view === 'studio' ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]' : 'opacity-80 hover:opacity-100'
              }`}
            >
              <Sparkles className="h-4 w-4" /> CV Studio
            </button>
            {user && (
              <button
                type="button"
                onClick={() => navigate('/dashboard')}
                className={`inline-flex items-center gap-1.5 rounded-lg px-3 py-2 text-sm font-medium transition cursor-pointer ${
                  route.view === 'dashboard' ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]' : 'opacity-80 hover:opacity-100'
                }`}
              >
                <FolderKanban className="h-4 w-4" /> My CVs
              </button>
            )}
            {isAdmin && (
              <button
                type="button"
                onClick={() => navigate('/admin')}
                className={`inline-flex items-center gap-1.5 rounded-lg px-3 py-2 text-sm font-medium transition cursor-pointer ${
                  route.view === 'admin' ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]' : 'opacity-80 hover:opacity-100'
                }`}
              >
                <ShieldCheck className="h-4 w-4" /> Admin Themes
              </button>
            )}
          </nav>

          {/* Right Controls */}
          <div className="hidden md:flex items-center gap-2.5">
            {siteSettings.allowUserThemeOverride && (
              <div className="inline-flex items-center gap-1.5 rounded-lg border border-[var(--ic-nav-border)] px-2 py-1 text-xs">
                <Palette className="h-3.5 w-3.5 opacity-75" />
                <select
                  aria-label="Theme override"
                  value={effectiveTheme}
                  onChange={(e) => setUserOverride(e.target.value as ThemeId)}
                  className="bg-transparent text-xs font-medium focus:outline-none cursor-pointer"
                  style={{ color: 'var(--ic-nav-text)' }}
                >
                  {THEMES.map((t) => (
                    <option key={t.id} value={t.id} className="text-slate-900 bg-white">
                      {t.name}
                    </option>
                  ))}
                </select>
              </div>
            )}

            {user ? (
              <div className="flex items-center gap-2">
                <span className="text-xs font-medium opacity-85">{user.fullName}</span>
                <Button
                  size="sm"
                  variant="secondary"
                  onClick={() => {
                    logout();
                    navigate('/');
                    notify('Signed out.');
                  }}
                >
                  <LogOut className="h-3.5 w-3.5" /> Sign Out
                </Button>
              </div>
            ) : (
              <Button size="sm" onClick={() => setShowAuth(true)}>
                <LogIn className="h-3.5 w-3.5" /> Sign In / Admin
              </Button>
            )}
          </div>

          {/* Mobile Hamburger */}
          <button
            type="button"
            className="md:hidden p-2 rounded-lg cursor-pointer"
            onClick={() => setMobileMenuOpen((v) => !v)}
            aria-label="Toggle Menu"
          >
            {mobileMenuOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
        </div>

        {/* Mobile Drawer */}
        {mobileMenuOpen && (
          <div className="md:hidden border-t border-[var(--ic-nav-border)] px-4 py-3 space-y-2">
            <button
              type="button"
              onClick={() => navigate('/')}
              className="block w-full text-left rounded-lg px-3 py-2 text-sm font-medium"
            >
              CV Studio
            </button>
            {user && (
              <button
                type="button"
                onClick={() => navigate('/dashboard')}
                className="block w-full text-left rounded-lg px-3 py-2 text-sm font-medium"
              >
                My CVs
              </button>
            )}
            {isAdmin && (
              <button
                type="button"
                onClick={() => navigate('/admin')}
                className="block w-full text-left rounded-lg px-3 py-2 text-sm font-medium"
              >
                Admin Themes & Settings
              </button>
            )}
            <div className="pt-2 border-t border-[var(--ic-nav-border)] flex items-center justify-between gap-2">
              {user ? (
                <>
                  <span className="text-xs opacity-80">{user.email}</span>
                  <Button size="sm" variant="secondary" onClick={logout}>
                    Sign Out
                  </Button>
                </>
              ) : (
                <Button size="sm" className="w-full" onClick={() => setShowAuth(true)}>
                  Sign In / Admin Login
                </Button>
              )}
            </div>
          </div>
        )}
      </header>

      {/* Main Content */}
      <main className="flex-1 max-w-7xl w-full mx-auto px-4 sm:px-6 py-6 sm:py-8">
        {route.view === 'public' && (
          <PublicCvPage slug={route.slug} onBackHome={() => navigate('/')} />
        )}

        {route.view === 'studio' && (
          <StudioPage
            templates={templates}
            loadedCv={loadedCv}
            onSaved={setLoadedCv}
            onRequireAuth={() => setShowAuth(true)}
            onNavigatePublic={(slug) => navigate(`/cv/${slug}`)}
            notify={notify}
          />
        )}

        {route.view === 'dashboard' &&
          (user ? (
            <DashboardPage
              onOpenCv={(cv) => {
                setLoadedCv(cv);
                navigate('/');
              }}
              onCreateNew={() => {
                setLoadedCv(null);
                navigate('/');
              }}
              onNavigatePublic={(slug) => navigate(`/cv/${slug}`)}
              notify={notify}
            />
          ) : (
            <div className="text-center py-12 space-y-3">
              <p className="text-sm text-[var(--ic-muted)]">Sign in to view your saved CVs and private scores.</p>
              <Button onClick={() => setShowAuth(true)}>Sign In</Button>
            </div>
          ))}

        {route.view === 'admin' &&
          (isAdmin ? (
            <AdminPage onTemplatesChanged={loadTemplates} notify={notify} />
          ) : (
            <div className="text-center py-12 space-y-3">
              <p className="text-sm text-[var(--ic-muted)]">Administrator access required to change global themes.</p>
              <Button onClick={() => setShowAuth(true)}>Sign In as Admin</Button>
            </div>
          ))}
      </main>

      {/* Toast Notification */}
      {toast && (
        <div className="no-print fixed bottom-5 right-5 z-50">
          <div
            className={`rounded-xl px-4 py-3 text-xs font-semibold text-white shadow-lg ${
              toast.type === 'error' ? 'bg-rose-600' : 'bg-slate-900'
            }`}
          >
            {toast.msg}
          </div>
        </div>
      )}

      {showAuth && (
        <AuthModal
          onClose={() => setShowAuth(false)}
          onSuccess={() => {}}
          notify={notify}
        />
      )}
    </div>
  );
}

export default function App() {
  return (
    <ThemeProvider>
      <AuthProvider>
        <InnerApp />
      </AuthProvider>
    </ThemeProvider>
  );
}
