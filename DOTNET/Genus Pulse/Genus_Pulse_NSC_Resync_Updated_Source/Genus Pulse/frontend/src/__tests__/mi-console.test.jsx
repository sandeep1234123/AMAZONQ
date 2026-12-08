// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { miApi } from '../api/miClient'
import MiConsolePage from '../pages/mi/MiConsolePage'

vi.mock('../api/miClient', () => ({
  miApi: {
    searchTracker: vi.fn(),
    getTrackerHierarchy: vi.fn(),
    getDashboardOverview: vi.fn(),
    getTrackerInstallationTypeCounts: vi.fn(),
    exportExcel: vi.fn()
  }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({ hasPermission: () => false })
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('meter tracker installation type filters', () => {
  let host
  let root

  beforeEach(() => {
    miApi.searchTracker.mockResolvedValue({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 25
    })
    miApi.getTrackerHierarchy.mockResolvedValue([])
    miApi.getDashboardOverview.mockResolvedValue([])
    miApi.getTrackerInstallationTypeCounts.mockResolvedValue([
      { installType: 'WC', totalCount: 42 }
    ])
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.restoreAllMocks()
  })

  it('shows installation counts and applies a type filter when its count is clicked', async () => {
    await act(async () => {
      root.render(createElement(MiConsolePage))
      await Promise.resolve()
    })

    expect(host.textContent).toContain('42')
    expect(host.textContent).toContain('LTCT METER')
    expect(host.textContent).toContain('WC METER')
    expect(host.textContent).toContain('FEEDER METER')
    expect(host.textContent).toContain('DT METER')
    expect(host.textContent).toContain('HTCT METER')
    expect(host.textContent).not.toContain('Loading project name')
    expect(host.textContent).not.toContain('LIVE — API')
    expect(host.textContent).not.toContain('Admin User')

    const clearButton = [...host.querySelectorAll('button')]
      .find(button => button.textContent === 'Clear')
    const applyButton = [...host.querySelectorAll('button')]
      .find(button => button.textContent === 'Apply Filters')
    expect(clearButton.parentElement).toBe(applyButton.parentElement)
    expect(clearButton.parentElement.style.display).toBe('flex')

    await act(async () => {
      host.querySelector('button[aria-label="Show 42 WC METER"]').click()
      await Promise.resolve()
    })

    expect(miApi.searchTracker).toHaveBeenLastCalledWith(
      expect.objectContaining({
        installTypes: ['WC'],
        page: 1
      })
    )
  })
})
