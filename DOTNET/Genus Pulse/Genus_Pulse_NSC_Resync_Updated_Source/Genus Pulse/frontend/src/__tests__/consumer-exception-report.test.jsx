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
    syncMissing: vi.fn(),
    syncMissingMobiles: vi.fn()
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
  missingMobileConsumers: [{
    consumerNumber: 'portal-001',
    consumerName: 'Portal Consumer',
    mobileNumber: '9876543210',
    meterNo: 'meter-portal-001',
    installType: 'WC Meter'
  }],
  missingConsumers: Array.from({ length: 51 }, (_, index) => ({
    consumerNumber: `consumer-${String(index + 1).padStart(3, '0')}`,
    consumerName: `Consumer ${index + 1}`,
    mobileNumber: null,
    meterNo: `meter-${index + 1}`,
    installType: 'WC Meter'
  }))
}

const setInputValue = (input, value) => {
  const setter = Object.getOwnPropertyDescriptor(
    window.HTMLInputElement.prototype,
    'value'
  ).set
  setter.call(input, value)
  input.dispatchEvent(new Event('input', { bubbles: true }))
}

describe('consumer exception report list', () => {
  let host
  let root

  beforeEach(() => {
    vi.clearAllMocks()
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
    consumerExceptionReportApi.syncMissingMobiles.mockImplementation(numbers =>
      Promise.resolve({
        requestedCount: numbers.length,
        updatedCount: numbers.length,
        alreadyPopulatedCount: 0,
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
    const batchSizeInput = host.querySelector('#consumer-report-batch-size')
    expect(batchSizeInput.value).toBe('1000')
    expect(host.querySelectorAll('#consumer-exception-list tr')).toHaveLength(50)
    expect(host.querySelectorAll('#consumer-exception-list input[type="checkbox"]:checked'))
      .toHaveLength(0)
    expect([...host.querySelectorAll('button')]
      .some(button => button.textContent.includes('Push Selected (0)'))).toBe(true)

    await act(async () => {
      host.querySelector('thead input[type="checkbox"]').click()
    })
    expect(host.querySelectorAll('#consumer-exception-list input[type="checkbox"]:checked'))
      .toHaveLength(50)
    expect([...host.querySelectorAll('button')]
      .some(button => button.textContent.includes('Push Selected (51)'))).toBe(true)

    await act(async () => setInputValue(batchSizeInput, '50'))
    expect(batchSizeInput.value).toBe('50')

    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.trim() === 'Next')
        .click()
    })
    expect(host.querySelectorAll('#consumer-exception-list tr')).toHaveLength(1)
    expect(host.querySelector('#consumer-exception-list')?.textContent).toContain('consumer-051')
    expect(host.querySelector('#consumer-exception-list input[type="checkbox"]')?.checked)
      .toBe(true)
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

  it('shows Report 2 and repushes the selected master mobile to the portal', async () => {
    const report2 = {
      ...report,
      missingMobileConsumers: Array.from({ length: 3 }, (_, index) => ({
        consumerNumber: `portal-${String(index + 1).padStart(3, '0')}`,
        consumerName: `Portal Consumer ${index + 1}`,
        mobileNumber: `987654321${index}`,
        meterNo: `meter-portal-${index + 1}`,
        installType: 'WC Meter'
      }))
    }
    consumerExceptionReportApi.getReport.mockResolvedValue(report2)
    await act(async () => root.render(createElement(ConsumerExceptionReportPage)))

    expect(host.textContent).toContain('Report 2 — Missing Mobile No. on Consumer Portal')
    expect(host.textContent).toContain('portal-001')
    const mobileCountCard = [...host.querySelectorAll('.card')]
      .find(card => card.textContent.includes('Missing Mobile No. at Consumer Portal'))
    expect(mobileCountCard?.textContent).toContain('3')
    const batchSizeInput = host.querySelector('#consumer-mobile-report-batch-size')
    expect(batchSizeInput.value).toBe('1000')
    await act(async () => setInputValue(batchSizeInput, '2'))
    expect(batchSizeInput.value).toBe('2')
    const mobileRowCheckbox = host.querySelector(
      'input[aria-label="Select consumer portal-001 for mobile re-push"]'
    )
    expect(mobileRowCheckbox.checked).toBe(true)

    await act(async () => {
      mobileRowCheckbox.click()
    })
    expect([...host.querySelectorAll('button')]
      .some(button => button.textContent.includes('Re-push Selected (2)'))).toBe(true)

    vi.spyOn(window, 'confirm').mockReturnValue(true)
    await act(async () => {
      mobileRowCheckbox.click()
    })

    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Re-push Selected (3)'))
        .click()
      await new Promise(resolve => setTimeout(resolve, 0))
    })

    expect(consumerExceptionReportApi.syncMissingMobiles)
      .toHaveBeenNthCalledWith(1, ['portal-001', 'portal-002'])
    expect(consumerExceptionReportApi.syncMissingMobiles)
      .toHaveBeenNthCalledWith(2, ['portal-003'])
    expect(host.textContent).toContain('Mobile re-push completed: 3 updated')
  })
})
