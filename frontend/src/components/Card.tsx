import clsx from 'clsx';
import type { ReactNode } from 'react';

export function Card({
  children,
  className,
  as: As = 'div'
}: {
  children: ReactNode;
  className?: string;
  as?: 'div' | 'section' | 'article';
}) {
  return (
    <As
      className={clsx(
        'rounded-2xl border bg-white/80 backdrop-blur p-6',
        'border-slate-200 shadow-[0_20px_50px_-30px_rgba(15,23,42,0.18)]',
        'dark:border-slate-900/80 dark:bg-slate-950/60 dark:shadow-[0_30px_80px_-40px_rgba(124,92,255,0.35)]',
        className
      )}
    >
      {children}
    </As>
  );
}
