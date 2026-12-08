// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { meterInventoryApi } from '../api/client'
import MeterInventoryPage from '../pages/MeterInventoryPage'

vi.mock('../api/client', () => ({
  meterInventoryApi: {
    search: vi.fn(),
    exportExcel: vi.fn(),
    changeToInventory: vi.fn()
  }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({
    fullName: 'Test User',
    hasPermission: () => true
  })
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('meter inventory restrictions and input limit', () => {
  let host
  let root

  const fillMeters = async values => {
    await act(async () => {
      const textarea = host.querySelector('textarea')
      const setter = Object.getOwnPropertyDescriptor(
        HTMLTextAreaElement.prototype,
        'value'
      ).set
      setter.call(textarea, values.join(', '))
      textarea.dispatchEvent(new Event('input', { bubbles: true }))
    })
  }

  const inspect = async () => {
    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Inspect Assets'))
        .click()
      await Promise.resolve()
    })
  }

  beforeEach(() => {
    meterInventoryApi.search.mockResolvedValue({ items: [] })
    meterInventoryApi.exportExcel.mockResolvedValue(
      new Blob(['excel workbook'])
    )
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('accepts 1000 unique meters and rejects 1001', async () => {
    await act(async () => root.render(createElement(MeterInventoryPage)))

    await fillMeters(Array.from({ length: 1000 }, (_, index) => `meter-${index}`))
    expect(host.textContent).toContain('1000 unique meter(s) · Maximum 1000')
    await inspect()
    expect(meterInventoryApi.search).toHaveBeenCalledWith(
      Array.from({ length: 1000 }, (_, index) => `meter-${index}`)
    )

    await fillMeters(Array.from({ length: 1001 }, (_, index) => `meter-${index}`))
    await inspect()
    expect(host.textContent).toContain('Maximum 1000 meters allowed.')
    expect(meterInventoryApi.search).toHaveBeenCalledTimes(1)
  })

  it('shows separate lists and downloads eligible and restricted Excel files', async () => {
    meterInventoryApi.search.mockResolvedValue({
      items: [
        {
          meterNo: 'eligible-1',
          canMoveToInventory: true,
          isSmToSm: false
        },
        {
          meterNo: 'restricted-1',
          canMoveToInventory: false,
          isSmToSm: false,
          restrictionReason: 'Blocked, "review required"'
        }
      ]
    })
    const createObjectURL = vi.fn(() => 'blob:restricted-meters')
    vi.stubGlobal('URL', {
      createObjectURL,
      revokeObjectURL: vi.fn()
    })
    const clickedDownloads = []
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function () {
      clickedDownloads.push(this.download)
    })

    await act(async () => root.render(createElement(MeterInventoryPage)))
    await fillMeters(['eligible-1', 'restricted-1'])
    await inspect()

    const tables = host.querySelectorAll('table')
    expect(tables[0].textContent).toContain('eligible-1')
    expect(tables[0].textContent).not.toContain('restricted-1')
    expect(tables[1].textContent).toContain('restricted-1')

    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Download Eligible Excel'))
        .click()
      await Promise.resolve()
    })
    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Download Not Eligible Excel'))
        .click()
      await Promise.resolve()
    })

    expect(meterInventoryApi.exportExcel).toHaveBeenNthCalledWith(
      1,
      'eligible',
      [expect.objectContaining({ meterNo: 'eligible-1' })]
    )
    expect(meterInventoryApi.exportExcel).toHaveBeenNthCalledWith(
      2,
      'not-eligible',
      [expect.objectContaining({ meterNo: 'restricted-1' })]
    )
    expect(createObjectURL).toHaveBeenCalledTimes(2)
    expect(clickedDownloads).toEqual([
      expect.stringMatching(/^Eligible_Meters_\d{4}-\d{2}-\d{2}\.xlsx$/),
      expect.stringMatching(/^Not_Eligible_Meters_\d{4}-\d{2}-\d{2}\.xlsx$/)
    ])
  })

  it('shows a friendly retry message when the inspection times out', async () => {
    meterInventoryApi.search.mockRejectedValueOnce({
      response: {
        status: 504,
        data: { message: 'The database request timed out. Please try again.' }
      }
    })

    await act(async () => root.render(createElement(MeterInventoryPage)))
    await fillMeters(['meter-1'])
    await inspect()

    expect(host.textContent).toContain(
      'The asset database did not respond in time. Please try again shortly. If the problem persists, contact support.'
    )
  })

  it('asks users to verify audit and status after an inventory timeout', async () => {
    meterInventoryApi.search.mockResolvedValue({
      items: [{ meterNo: 'meter-1', canMoveToInventory: true }]
    })
    meterInventoryApi.changeToInventory.mockRejectedValueOnce({
      response: { status: 504 }
    })
    vi.spyOn(window, 'confirm').mockReturnValue(true)

    await act(async () => root.render(createElement(MeterInventoryPage)))
    await fillMeters(['meter-1'])
    await inspect()

    await act(async () => {
      [...host.querySelectorAll('button')]
        .find(button => button.textContent.includes('Change to Inventory'))
        .click()
      await Promise.resolve()
    })

    expect(host.textContent).toContain(
      'The inventory request timed out. Check the audit log and current meter status before retrying.'
    )
  })
})
