import { create } from 'zustand'
import { persist } from 'zustand/middleware'

export const THEMES = {
  emerald: {
    name: 'Emerald',
    sidebar: 'from-emerald-950 via-emerald-900 to-teal-900',
    accent: 'emerald',
    primary: '#059669',
    primaryHover: '#047857',
    light: '#d1fae5',
    badge: 'bg-emerald-100 text-emerald-800',
    dot: 'bg-emerald-500',
    ring: 'focus:ring-emerald-400',
    btn: 'bg-emerald-600 hover:bg-emerald-700',
    tag: 'bg-emerald-50 text-emerald-700',
    icon: 'text-emerald-600',
    iconBg: 'bg-emerald-50 group-hover:bg-emerald-100',
    border: 'hover:border-emerald-300',
    selected: 'bg-emerald-50 border-emerald-200',
    gradient: 'from-emerald-500 to-teal-600',
    kpi: ['from-emerald-500 to-teal-500','from-blue-500 to-indigo-500','from-violet-500 to-purple-500','from-amber-500 to-orange-500','from-green-500 to-emerald-500','from-yellow-500 to-amber-500','from-red-500 to-rose-500'],
  },
  violet: {
    name: 'Violet',
    sidebar: 'from-violet-950 via-violet-900 to-purple-900',
    accent: 'violet',
    primary: '#7c3aed',
    primaryHover: '#6d28d9',
    light: '#ede9fe',
    badge: 'bg-violet-100 text-violet-800',
    dot: 'bg-violet-500',
    ring: 'focus:ring-violet-400',
    btn: 'bg-violet-600 hover:bg-violet-700',
    tag: 'bg-violet-50 text-violet-700',
    icon: 'text-violet-600',
    iconBg: 'bg-violet-50 group-hover:bg-violet-100',
    border: 'hover:border-violet-300',
    selected: 'bg-violet-50 border-violet-200',
    gradient: 'from-violet-500 to-purple-600',
    kpi: ['from-violet-500 to-purple-500','from-blue-500 to-indigo-500','from-pink-500 to-rose-500','from-amber-500 to-orange-500','from-green-500 to-emerald-500','from-yellow-500 to-amber-500','from-red-500 to-rose-500'],
  },
  ocean: {
    name: 'Ocean',
    sidebar: 'from-sky-950 via-sky-900 to-blue-900',
    accent: 'sky',
    primary: '#0284c7',
    primaryHover: '#0369a1',
    light: '#e0f2fe',
    badge: 'bg-sky-100 text-sky-800',
    dot: 'bg-sky-500',
    ring: 'focus:ring-sky-400',
    btn: 'bg-sky-600 hover:bg-sky-700',
    tag: 'bg-sky-50 text-sky-700',
    icon: 'text-sky-600',
    iconBg: 'bg-sky-50 group-hover:bg-sky-100',
    border: 'hover:border-sky-300',
    selected: 'bg-sky-50 border-sky-200',
    gradient: 'from-sky-500 to-blue-600',
    kpi: ['from-sky-500 to-blue-500','from-indigo-500 to-violet-500','from-cyan-500 to-teal-500','from-amber-500 to-orange-500','from-green-500 to-emerald-500','from-yellow-500 to-amber-500','from-red-500 to-rose-500'],
  },
  rose: {
    name: 'Rose',
    sidebar: 'from-rose-950 via-rose-900 to-pink-900',
    accent: 'rose',
    primary: '#e11d48',
    primaryHover: '#be123c',
    light: '#ffe4e6',
    badge: 'bg-rose-100 text-rose-800',
    dot: 'bg-rose-500',
    ring: 'focus:ring-rose-400',
    btn: 'bg-rose-600 hover:bg-rose-700',
    tag: 'bg-rose-50 text-rose-700',
    icon: 'text-rose-600',
    iconBg: 'bg-rose-50 group-hover:bg-rose-100',
    border: 'hover:border-rose-300',
    selected: 'bg-rose-50 border-rose-200',
    gradient: 'from-rose-500 to-pink-600',
    kpi: ['from-rose-500 to-pink-500','from-blue-500 to-indigo-500','from-violet-500 to-purple-500','from-amber-500 to-orange-500','from-green-500 to-emerald-500','from-yellow-500 to-amber-500','from-red-500 to-rose-500'],
  },
  slate: {
    name: 'Slate',
    sidebar: 'from-slate-950 via-slate-900 to-gray-900',
    accent: 'slate',
    primary: '#475569',
    primaryHover: '#334155',
    light: '#f1f5f9',
    badge: 'bg-slate-100 text-slate-800',
    dot: 'bg-slate-500',
    ring: 'focus:ring-slate-400',
    btn: 'bg-slate-700 hover:bg-slate-800',
    tag: 'bg-slate-50 text-slate-700',
    icon: 'text-slate-600',
    iconBg: 'bg-slate-50 group-hover:bg-slate-100',
    border: 'hover:border-slate-300',
    selected: 'bg-slate-50 border-slate-200',
    gradient: 'from-slate-600 to-gray-700',
    kpi: ['from-slate-500 to-gray-600','from-blue-500 to-indigo-500','from-violet-500 to-purple-500','from-amber-500 to-orange-500','from-green-500 to-emerald-500','from-yellow-500 to-amber-500','from-red-500 to-rose-500'],
  },
}

export const useThemeStore = create(
  persist(
    (set) => ({
      themeKey: 'emerald',
      setTheme: (key) => set({ themeKey: key }),
      getTheme: () => {
        // accessed via getState()
      }
    }),
    { name: 'genuspulse-theme' }
  )
)

export function useTheme() {
  const { themeKey } = useThemeStore()
  return THEMES[themeKey] ?? THEMES.emerald
}
