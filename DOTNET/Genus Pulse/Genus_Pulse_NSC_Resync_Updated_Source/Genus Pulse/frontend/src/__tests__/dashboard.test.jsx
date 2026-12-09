// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { MemoryRouter } from 'react-router-dom'
import { dashboardApi, systemApi } from '../api/client'
import DashboardPage from '../pages/DashboardPage'

vi.mock('../api/client', () => ({
  dashboardApi: {
    getSummary: vi.fn(),
    getStatusOverview: vi.fn()
  },
  systemApi: {
    getConnections: vi.fn()
  }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({
    permissions: [],
    role: 'Administrator'
  })
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('dashboard overview', () => {
  let host
  let root

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.clearAllMocks()
  })

  it('shows lifecycle totals first and places subdued sync status below the distribution graph', async () => {
    dashboardApi.getSummary.mockResolvedValue({
      total_installations: 5428547,
      synced_count: 0,
      pending_count: 0,
      failed_count: 0
    })
    dashboardApi.getStatusOverview.mockResolvedValue([
      { statusName: 'Inventory', totalCount: 79815 },
      { statusName: 'Installed', totalCount: 5305947 },
      { statusName: 'HandoverUtility', totalCount: 40 },
      { statusName: 'Provision', totalCount: 0 },
      { statusName: 'Scrapped', totalCount: 42745 }
    ])
    systemApi.getConnections.mockResolvedValue({
      projectName: 'JV VNL',
      targetEnvironment: 'Production',
      connections: [
        { connectionKind: 'Default', status: 'connected', latencyMilliseconds: 12 },
        { connectionKind: 'Consumer', status: 'connected', latencyMilliseconds: 14 },
        { connectionKind: 'MDMS', status: 'connected', latencyMilliseconds: 16 }
      ]
    })

    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)

    await act(async () => {
      root.render(createElement(
        MemoryRouter,
        null,
        createElement(DashboardPage)
      ))
      await Promise.resolve()
    })

    const text = host.textContent
    expect(text.indexOf('Meter lifecycle')).toBeLessThan(text.indexOf('Integration sync'))
    expect(text).toContain('54,28,547')
    const donutCount = host.querySelector('[aria-label="Meter lifecycle distribution chart"]')
      ?.parentElement.querySelector('.absolute.inset-0 span')
    expect(donutCount?.textContent).toBe('54,28,547')
    expect(text).toContain('Inventory')
    expect(text).toContain('Installed')
    expect(text).toContain('Handover Utility')
    expect(text).toContain('Lifecycle distribution')
    expect(text).toContain('Synced')
    expect(text).toContain('Pending')
    expect(text).toContain('Failed')
    expect(host.querySelector('[aria-label="Meter lifecycle distribution chart"]')).not.toBeNull()
  })
})
