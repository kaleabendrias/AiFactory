import type { Config } from 'tailwindcss';

export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  darkMode: 'class',
  theme: {
    extend: {
      fontFamily: {
        display: ['Inter', 'system-ui', 'sans-serif'],
        mono: ['JetBrains Mono', 'ui-monospace', 'monospace']
      },
      colors: {
        accent: {
          DEFAULT: '#7c5cff',
          soft: '#a594ff'
        }
      },
      boxShadow: {
        glow: '0 0 0 1px rgba(124,92,255,0.4), 0 12px 40px -12px rgba(124,92,255,0.45)'
      }
    }
  },
  plugins: []
} satisfies Config;
