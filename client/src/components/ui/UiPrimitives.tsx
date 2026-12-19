import type { ButtonHTMLAttributes, ReactNode } from 'react';

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger';
  size?: 'sm' | 'md' | 'lg';
}

export function Button({
  variant = 'primary',
  size = 'md',
  className = '',
  children,
  ...props
}: ButtonProps) {
  const sizes = {
    sm: 'px-3 py-1.5 text-xs',
    md: 'px-4 py-2 text-sm',
    lg: 'px-5 py-2.5 text-sm',
  }[size];

  const base =
    'inline-flex items-center justify-center gap-2 rounded-lg font-medium transition-all cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed';

  const variantClasses = {
    primary: 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)] hover:bg-[var(--ic-primary-hover)] shadow-sm',
    secondary:
      'bg-[var(--ic-surface)] text-[var(--ic-text)] border border-[var(--ic-border)] hover:bg-[var(--ic-surface-alt)]',
    ghost: 'text-[var(--ic-muted)] hover:text-[var(--ic-text)] hover:bg-[var(--ic-surface-alt)]',
    danger: 'bg-rose-600 text-white hover:bg-rose-700',
  }[variant];

  return (
    <button className={`${base} ${sizes} ${variantClasses} ${className}`} {...props}>
      {children}
    </button>
  );
}

export function Card({
  children,
  className = '',
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={`rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface)] shadow-sm ${className}`}
    >
      {children}
    </div>
  );
}

export function Badge({
  children,
  tone = 'primary',
  className = '',
}: {
  children: ReactNode;
  tone?: 'primary' | 'success' | 'warning' | 'danger' | 'neutral';
  className?: string;
}) {
  const styles = {
    primary: 'bg-[var(--ic-primary-soft)] text-[var(--ic-primary)]',
    success: 'bg-emerald-100 text-emerald-800',
    warning: 'bg-amber-100 text-amber-800',
    danger: 'bg-rose-100 text-rose-800',
    neutral: 'bg-[var(--ic-surface-alt)] text-[var(--ic-muted)] border border-[var(--ic-border)]',
  }[tone];

  return (
    <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-semibold ${styles} ${className}`}>
      {children}
    </span>
  );
}

export function ScoreRing({ score, grade, size = 104 }: { score: number; grade: string; size?: number }) {
  const strokeWidth = 9;
  const radius = (size - strokeWidth) / 2;
  const circumference = 2 * Math.PI * radius;
  const clamped = Math.max(0, Math.min(100, score));
  const offset = circumference - (clamped / 100) * circumference;

  const ringColor =
    clamped >= 80 ? '#10b981' : clamped >= 65 ? '#0284c7' : clamped >= 50 ? '#f59e0b' : '#e11d48';

  return (
    <div className="relative inline-flex items-center justify-center" style={{ width: size, height: size }}>
      <svg width={size} height={size} className="-rotate-90">
        <circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          fill="none"
          stroke="var(--ic-border)"
          strokeWidth={strokeWidth}
        />
        <circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          fill="none"
          stroke={ringColor}
          strokeWidth={strokeWidth}
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={offset}
          style={{ transition: 'stroke-dashoffset 0.5s ease' }}
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center">
        <span className="text-2xl font-bold leading-none">{clamped}</span>
        <span className="text-[11px] font-semibold uppercase tracking-wide text-[var(--ic-muted)] mt-0.5">
          Grade {grade}
        </span>
      </div>
    </div>
  );
}
