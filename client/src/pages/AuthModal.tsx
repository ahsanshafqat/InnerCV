import { X } from 'lucide-react';
import { useState } from 'react';
import { ApiError } from '../api/client';
import { Button, Card } from '../components/ui/UiPrimitives';
import { useAuth } from '../context/AuthContext';

interface Props {
  onClose: () => void;
  onSuccess: () => void;
  notify: (msg: string, type?: 'success' | 'error') => void;
}

export function AuthModal({ onClose, onSuccess, notify }: Props) {
  const { login, register } = useAuth();
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try {
      if (mode === 'login') {
        const u = await login(email, password);
        notify(`Welcome back, ${u.fullName}!`);
      } else {
        const u = await register(fullName, email, password);
        notify(`Account created for ${u.fullName}!`);
      }
      onSuccess();
      onClose();
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Authentication failed.', 'error');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-xs">
      <Card className="w-full max-w-md p-6 space-y-5 relative">
        <button
          type="button"
          onClick={onClose}
          className="absolute right-4 top-4 text-[var(--ic-muted)] hover:text-[var(--ic-text)] cursor-pointer"
          aria-label="Close"
        >
          <X className="h-5 w-5" />
        </button>

        <div>
          <h2 className="text-xl font-bold">{mode === 'login' ? 'Sign In' : 'Create Account'}</h2>
          <p className="text-xs text-[var(--ic-muted)] mt-1">
            Save online CVs, generate public share links, and keep private ratings in your dashboard.
          </p>
        </div>

        <form onSubmit={submit} className="space-y-3.5">
          {mode === 'register' && (
            <div>
              <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Full Name</label>
              <input
                required
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                className="w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-3 py-2 text-sm"
                placeholder="Alex Morgan"
              />
            </div>
          )}
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Email</label>
            <input
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-3 py-2 text-sm"
              placeholder="you@example.com"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Password</label>
            <input
              type="password"
              required
              minLength={8}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-3 py-2 text-sm"
              placeholder="Min. 8 characters"
            />
          </div>

          <Button type="submit" className="w-full" disabled={busy}>
            {busy ? 'Please wait...' : mode === 'login' ? 'Sign In' : 'Create Account'}
          </Button>
        </form>

        {/* Quick demo account fillers */}
        {mode === 'login' && (
          <div className="rounded-lg bg-[var(--ic-surface-alt)] border border-[var(--ic-border)] p-3 space-y-2">
            <p className="text-[11px] font-semibold uppercase tracking-wider text-[var(--ic-muted)]">Quick Demo Credentials</p>
            <div className="flex flex-wrap gap-2">
              <Button
                type="button"
                size="sm"
                variant="secondary"
                onClick={() => {
                  setEmail('alex@innercv.com');
                  setPassword('User@12345');
                }}
              >
                Fill Demo User
              </Button>
              <Button
                type="button"
                size="sm"
                variant="secondary"
                onClick={() => {
                  setEmail('admin@innercv.com');
                  setPassword('Admin@12345');
                }}
              >
                Fill Admin (Theme Controls)
              </Button>
            </div>
          </div>
        )}

        <p className="text-center text-xs text-[var(--ic-muted)]">
          {mode === 'login' ? "Don't have an account? " : 'Already have an account? '}
          <button
            type="button"
            className="font-semibold text-[var(--ic-primary)] hover:underline cursor-pointer"
            onClick={() => setMode(mode === 'login' ? 'register' : 'login')}
          >
            {mode === 'login' ? 'Register' : 'Sign In'}
          </button>
        </p>
      </Card>
    </div>
  );
}
