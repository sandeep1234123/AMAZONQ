// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { MemoryRouter } from 'react-router-dom'
import { systemApi } from '../api/client'
import { miApi } from '../api/miClient'
import Layout from '../components/Layout'

vi.mock('../api/client', () => ({
  systemApi: { getHealth: vi.fn() }
}))

vi.mock('../api/miClient', () => ({
  miApi: { getProjectName: vi.fn() }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({
    fullName: 'Admin User',
    role: 'Administrator',
    permissions: [],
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
    gradient: 'from-blue-500 to-blue-600'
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
    expect(host.querySelector('[aria-label="Database connection status: Live"]')).not.toBeNull()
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
