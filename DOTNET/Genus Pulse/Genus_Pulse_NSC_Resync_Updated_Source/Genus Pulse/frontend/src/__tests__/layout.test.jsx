// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { MemoryRouter } from 'react-router-dom'
import { systemApi } from '../api/client'
import { miApi } from '../api/miClient'
import Layout from '../components/Layout'

vi.mock('../api/client', () => ({
  systemApi: { getHealth: vi.fn(), getVersion: vi.fn() }
}))

vi.mock('../api/miClient', () => ({
  miApi: { getProjectName: vi.fn() }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({
    fullName: 'Admin User',
    role: 'Administrator',
    permissions: [],
    selectedProfile: {
      projectName: 'TN-97',
      targetEnvironment: 'Production'
    },
    logout: vi.fn()
  })
}))

vi.mock('../store/themeStore', () => ({
  useThemeStore: () => ({
    themeKey: 'blue',
    setTheme: vi.fn(),
    mode: 'light',
    toggleMode: vi.fn()
  }),
  useTheme: () => ({
    sidebar: 'from-slate-950 to-slate-900',
    gradient: 'from-blue-500 to-blue-600',
    primary: '#2563eb'
  }),
  THEMES: {
    blue: { gradient: 'from-blue-500 to-blue-600', name: 'Blue' }
  }
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('layout navigation', () => {
  let host
  let root

  beforeEach(() => {
    systemApi.getHealth.mockResolvedValue({ status: 'healthy' })
    systemApi.getVersion.mockResolvedValue({
      applicationVersion: '1.2.0',
      buildNumber: 'build-42',
      releaseDateUtc: '2026-12-08T00:00:00Z',
      environment: 'UAT'
    })
    miApi.getProjectName.mockResolvedValue('North District Monitoring')
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.clearAllMocks()
  })

  it('shows the configured project name and complete navigation labels', async () => {
    await act(async () => {
      root.render(createElement(
        MemoryRouter,
        null,
        createElement(Layout)
      ))
    })

    expect(await host.textContent).toContain('North District Monitoring')
    expect(host.textContent).toContain('Meter Number Tracker')
    expect(host.textContent).toContain('NSC Resync to WFM')
    expect(host.textContent).toContain('NSC Repush to UBS')
    expect(host.textContent).toContain('Meter Status to Inventory')
    expect(host.textContent).toContain('Exceptional Reports')
    expect(host.textContent).toContain('Audit Log')
    expect(host.textContent).toContain('System Logs')
    expect(host.textContent).toContain('Operations')
    expect(host.textContent).toContain('Scheduler')
    expect(host.textContent).toContain('Administration')
    expect(host.textContent).toContain('Audit & Logs')
    expect(host.textContent).toContain('Bulk Data Update Management')
    expect(host.querySelectorAll('nav.sidebar-nav a')).toHaveLength(12)
    expect(host.querySelector('nav.sidebar-nav.overflow-y-auto')).not.toBeNull()
    expect(host.querySelector('[aria-label="Breadcrumb"]')?.textContent).toContain('Dashboard')
    expect(host.querySelector('.sidebar-icon')?.style.getPropertyValue('--menu-icon-color')).not.toBe('')
    expect(host.querySelector('[aria-label="Database connection status: Live"]')).not.toBeNull()
    expect(host.querySelector('[aria-label="Application Version 1.2.0"]')).not.toBeNull()
    expect(host.querySelector('[aria-label="Build Number build-42"]')).not.toBeNull()
    expect(host.querySelector('[aria-label="Release Date 08 Dec 2026"]')).not.toBeNull()
    expect(host.querySelector('[aria-label="Environment UAT"]')).not.toBeNull()
    expect(host.textContent).toContain('North District Monitoring (TN-97 · Production)')
    expect(systemApi.getHealth).toHaveBeenCalled()
  })

  it('shows Offline when the database health check fails', async () => {
    systemApi.getHealth.mockRejectedValueOnce({ response: { status: 503 } })

    await act(async () => {
      root.render(createElement(
        MemoryRouter,
        null,
        createElement(Layout)
      ))
      await Promise.resolve()
    })

    expect(host.querySelector('[aria-label="Database connection status: Offline"]')).not.toBeNull()
  })
})
