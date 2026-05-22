import clsx from 'clsx';
import type { ButtonHTMLAttributes } from 'react';

type Variant = 'primary' | 'ghost' | 'danger';

export function Button({
  variant = 'primary',
  className,
  ...rest
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }) {
  const base =
    'inline-flex items-center justify-center gap-2 px-4 py-2 rounded-lg text-sm font-medium transition focus:outline-none focus:ring-2 focus:ring-accent/50 disabled:opacity-50 disabled:cursor-not-allowed';
  const variants: Record<Variant, string> = {
    primary:
      'bg-accent text-white hover:bg-accent-soft shadow-glow active:translate-y-px',
    ghost:
      'bg-white text-slate-700 hover:bg-slate-100 border border-slate-200 ' +
      'dark:bg-slate-900/60 dark:text-slate-200 dark:hover:bg-slate-800 dark:border-slate-800',
    danger: 'bg-rose-600/90 text-white hover:bg-rose-600'
  };
  return <button className={clsx(base, variants[variant], className)} {...rest} />;
}
