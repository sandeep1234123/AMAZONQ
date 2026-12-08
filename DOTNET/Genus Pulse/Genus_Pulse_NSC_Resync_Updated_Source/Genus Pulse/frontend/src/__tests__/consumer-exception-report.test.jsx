// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { consumerExceptionReportApi } from '../api/client'
import ConsumerExceptionReportPage from '../pages/ConsumerExceptionReportPage'

vi.mock('../api/client', () => ({
  consumerExceptionReportApi: {
    getReport: vi.fn(),
    exportExcel: vi.fn(),
    exportCsv: vi.fn(),
    syncMissing: vi.fn()
  }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({ hasPermission: () => true })
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

const report = {
  consumerPortalCount: 0,
  consumerMasterCount: 51,
  differenceCount: 51,
  missingConsumers: Array.from({ length: 51 }, (_, index) => ({
    consumerNumber: `consumer-${String(index + 1).padStart(3, '0')}`,
    consumerName: `Consumer ${index + 1}`,
    mobileNumber: null,
    meterNo: `meter-${index + 1}`,
    installType: 'WC Meter'
  }))
}

describe('consumer exception report list', () => {
  let host
  let root

  beforeEach(() => {
    consumerExceptionReportApi.getReport.mockResolvedValue(report)
    consumerExceptionReportApi.syncMissing.mockImplementation(numbers =>
      Promise.resolve({
        requestedCount: numbers.length,
        addedCount: numbers.length,
        alreadyPresentCount: 0,
        failedCount: 0,
        failures: []
      })
    )
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root)
      await act(async () => root.unmount())
    host?.remove()
    vi.restoreAllMocks()
  })

  it('paginates the missing list and reports progress while pushing batches', async () => {
    await act(async () => root.render(createElement(ConsumerExceptionReportPage)))
    expect(host.querySelectorAll('tbody tr')).toHaveLength(50)

    await act(async () => {
      host.querySelector('thead input[type="checkbox"]').click()
    })
    expect(host.querySelectorAll('tbody input[type="checkbox"]:checked')).toHaveLength(50)

    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.trim() === 'Next')
        .click()
    })
    expect(host.querySelectorAll('tbody tr')).toHaveLength(1)
    expect(host.querySelector('tbody')?.textContent).toContain('consumer-051')
    expect(host.querySelector('tbody input[type="checkbox"]')?.checked).toBe(true)
    expect([...host.querySelectorAll('button')]
      .some(button => button.textContent.includes('Deselect all'))).toBe(true)

    vi.spyOn(window, 'confirm').mockReturnValue(true)
    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Push Selected (51)'))
        .click()
      await new Promise(resolve => setTimeout(resolve, 0))
    })

    expect(consumerExceptionReportApi.syncMissing.mock.calls.map(([numbers]) => numbers.length))
      .toEqual([50, 1])
    expect(host.querySelector('[role="status"]')?.textContent).toContain('51 / 51 processed')
    expect(host.querySelector('[role="status"]')?.textContent).toContain('51 added')
  })
})
