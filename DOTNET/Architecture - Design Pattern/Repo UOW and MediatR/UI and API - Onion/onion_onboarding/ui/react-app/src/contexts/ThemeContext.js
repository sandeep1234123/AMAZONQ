import React, { createContext, useContext, useState, useEffect } from 'react';
import axios from 'axios';

const ThemeContext = createContext();

export const useTheme = () => {
  const context = useContext(ThemeContext);
  if (!context) {
    throw new Error('useTheme must be used within a ThemeProvider');
  }
  return context;
};

export const themes = {
  'mint-green': {
    name: 'Mint Green',
    primary: '#10b981',
    secondary: '#059669',
    accent: '#34d399',
    background: '#ffffff',
    surface: '#f0fdfa',
    surfaceHover: '#ccfbf1',
    text: '#065f46',
    textSecondary: '#047857',
    textMuted: '#6b7280',
    border: '#a7f3d0',
    borderLight: '#d1fae5',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#3b82f6',
    navBg: 'linear-gradient(135deg, #f0fdfa 0%, #ccfbf1 50%, #a7f3d0 100%)',
    cardBg: '#ffffff',
    modalBg: 'rgba(0, 0, 0, 0.6)',
    fontFamily: 'Inter, system-ui, -apple-system, sans-serif',
    opacity: { light: '10', medium: '25', heavy: '40' }
  },
  'coral-sunset': {
    name: 'Coral Sunset',
    primary: '#ff6b6b',
    secondary: '#ee5a52',
    accent: '#ff8e8e',
    background: '#ffffff',
    surface: '#fff5f5',
    surfaceHover: '#fed7d7',
    text: '#742a2a',
    textSecondary: '#9c4221',
    textMuted: '#6b7280',
    border: '#feb2b2',
    borderLight: '#fecaca',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#3b82f6',
    navBg: 'linear-gradient(135deg, #fff5f5 0%, #fed7d7 50%, #feb2b2 100%)',
    cardBg: '#ffffff',
    modalBg: 'rgba(0, 0, 0, 0.6)',
    fontFamily: 'Poppins, system-ui, -apple-system, sans-serif',
    opacity: { light: '10', medium: '25', heavy: '40' }
  },
  'neon-cyan': {
    name: 'Neon Cyan',
    primary: '#06b6d4',
    secondary: '#0891b2',
    accent: '#22d3ee',
    background: '#ffffff',
    surface: '#f0fdff',
    surfaceHover: '#cdfaff',
    text: '#164e63',
    textSecondary: '#0e7490',
    textMuted: '#6b7280',
    border: '#67e8f9',
    borderLight: '#a5f3fc',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#06b6d4',
    navBg: 'linear-gradient(135deg, #f0fdff 0%, #cdfaff 50%, #a5f3fc 100%)',
    cardBg: '#ffffff',
    modalBg: 'rgba(0, 0, 0, 0.6)',
    fontFamily: 'Roboto, system-ui, -apple-system, sans-serif',
    opacity: { light: '10', medium: '25', heavy: '40' }
  },
  'golden-amber': {
    name: 'Golden Amber',
    primary: '#f59e0b',
    secondary: '#d97706',
    accent: '#fbbf24',
    background: '#ffffff',
    surface: '#fffbeb',
    surfaceHover: '#fef3c7',
    text: '#78350f',
    textSecondary: '#92400e',
    textMuted: '#6b7280',
    border: '#fcd34d',
    borderLight: '#fde68a',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#3b82f6',
    navBg: 'linear-gradient(135deg, #fffbeb 0%, #fef3c7 50%, #fde68a 100%)',
    cardBg: '#ffffff',
    modalBg: 'rgba(0, 0, 0, 0.6)',
    fontFamily: 'Nunito, system-ui, -apple-system, sans-serif',
    opacity: { light: '10', medium: '25', heavy: '40' }
  },
  'royal-purple': {
    name: 'Royal Purple',
    primary: '#8b5cf6',
    secondary: '#7c3aed',
    accent: '#a78bfa',
    background: '#ffffff',
    surface: '#faf5ff',
    surfaceHover: '#f3e8ff',
    text: '#581c87',
    textSecondary: '#6b21a8',
    textMuted: '#6b7280',
    border: '#c4b5fd',
    borderLight: '#ddd6fe',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#8b5cf6',
    navBg: 'linear-gradient(135deg, #faf5ff 0%, #f3e8ff 50%, #ddd6fe 100%)',
    cardBg: '#ffffff',
    modalBg: 'rgba(0, 0, 0, 0.6)',
    fontFamily: 'Outfit, system-ui, -apple-system, sans-serif',
    opacity: { light: '10', medium: '25', heavy: '40' }
  },
  'dark-mode': {
    name: 'Dark Mode',
    primary: '#3b82f6',
    secondary: '#2563eb',
    accent: '#60a5fa',
    background: '#111827',
    surface: '#1f2937',
    surfaceHover: '#374151',
    text: '#f9fafb',
    textSecondary: '#d1d5db',
    textMuted: '#9ca3af',
    border: '#4b5563',
    borderLight: '#6b7280',
    success: '#10b981',
    warning: '#f59e0b',
    error: '#ef4444',
    info: '#3b82f6',
    navBg: 'linear-gradient(135deg, #1f2937 0%, #374151 50%, #4b5563 100%)',
    cardBg: '#1f2937',
    modalBg: 'rgba(0, 0, 0, 0.8)',
    fontFamily: 'JetBrains Mono, monospace',
    opacity: { light: '10', medium: '25', heavy: '40' }
  }
};

export const ThemeProvider = ({ children }) => {
  const [currentTheme, setCurrentTheme] = useState('mint-green');
  const [loading, setLoading] = useState(true);

  // Load Google Fonts
  React.useEffect(() => {
    const link = document.createElement('link');
    link.href = 'https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&family=Poppins:wght@300;400;500;600;700&family=Roboto:wght@300;400;500;700&family=Nunito:wght@300;400;500;600;700&family=Outfit:wght@300;400;500;600;700&family=JetBrains+Mono:wght@300;400;500;600;700&display=swap';
    link.rel = 'stylesheet';
    document.head.appendChild(link);
  }, []);

  useEffect(() => {
    loadTheme();
  }, []);

  const loadTheme = async () => {
    try {
      const response = await axios.get('https://localhost:7001/api/settings');
      const savedTheme = response.data?.theme || localStorage.getItem('cam-theme') || 'mint-green';
      setCurrentTheme(savedTheme);
    } catch (error) {
      const savedTheme = localStorage.getItem('cam-theme') || 'mint-green';
      setCurrentTheme(savedTheme);
    } finally {
      setLoading(false);
    }
  };

  const updateTheme = async (themeName) => {
    try {
      setCurrentTheme(themeName);
      localStorage.setItem('cam-theme', themeName);
      await axios.post('https://localhost:7001/api/settings', { theme: themeName });
    } catch (error) {
      localStorage.setItem('cam-theme', themeName);
    }
  };

  const theme = themes[currentTheme];

  const value = {
    currentTheme,
    theme,
    themes,
    updateTheme,
    loading
  };

  return (
    <ThemeContext.Provider value={value}>
      {children}
    </ThemeContext.Provider>
  );
};