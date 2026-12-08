// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { consumerSyncScheduleApi } from '../api/client'
import ConsumerSyncSchedulerPage from '../pages/ConsumerSyncSchedulerPage'

vi.mock('../api/client', () => ({
  consumerSyncScheduleApi: {
    get: vi.fn(),
    save: vi.fn()
  }
}))

vi.mock('../store/authStore', () => ({
  useAuthStore: () => ({
    selectedProfile: {
      projectName: 'Genus Pulse',
      targetEnvironment: 'Production'
    }
  })
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('consumer sync scheduler', () => {
  let host
  let root

  beforeEach(() => {
    consumerSyncScheduleApi.get.mockResolvedValue(null)
    consumerSyncScheduleApi.save.mockResolvedValue({
      data: {
        enabled: true,
        scheduleType: 'Daily',
        scheduleInterval: 2,
        intervalUnit: 'Minutes',
        monthlyDay: 1,
        runAtLocalTime: '03:30',
        timeZoneId: 'Asia/Kolkata',
        lastRunAtUtc: null,
        lastRunStatus: null,
        lastAddedCount: 0,
        lastAlreadyPresentCount: 0,
        lastFailedCount: 0,
        lastError: null
      },
      immediateRunQueued: true
    })
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.clearAllMocks()
  })

  it('saves the enabled daily schedule and reports its immediate run', async () => {
    await act(async () => {
      root.render(createElement(ConsumerSyncSchedulerPage))
      await Promise.resolve()
    })

    expect(host.textContent).toContain('Database profile: Genus Pulse — Production')
    const timeInput = host.querySelector('#consumer-sync-time')
    const setTimeValue = Object.getOwnPropertyDescriptor(
      window.HTMLInputElement.prototype,
      'value'
    ).set
    await act(async () => {
      setTimeValue.call(timeInput, '03:30')
      timeInput.dispatchEvent(new Event('input', { bubbles: true }))
      host.querySelector('input[type="checkbox"]').click()
    })

    await act(async () => {
      host.querySelector('form').dispatchEvent(
        new Event('submit', { bubbles: true, cancelable: true })
      )
      await Promise.resolve()
    })

    expect(consumerSyncScheduleApi.save).toHaveBeenCalledWith(
      expect.objectContaining({
        enabled: true,
        runAtLocalTime: '03:30',
        timeZoneId: expect.any(String)
      })
    )
    expect(host.querySelector('[role="status"]')?.textContent)
      .toContain('initial sync has been queued')
  })

  it('queues the first sync when an enabled schedule has never run', async () => {
    consumerSyncScheduleApi.get.mockResolvedValue({
      enabled: true,
      scheduleType: 'Daily',
      scheduleInterval: 2,
      intervalUnit: 'Minutes',
      monthlyDay: 1,
      runAtLocalTime: '02:00',
      timeZoneId: 'Asia/Calcutta',
      lastRunAtUtc: null,
      lastRunStatus: null,
      lastAddedCount: 0,
      lastAlreadyPresentCount: 0,
      lastFailedCount: 0,
      lastError: null
    })

    await act(async () => {
      root.render(createElement(ConsumerSyncSchedulerPage))
      await Promise.resolve()
    })

    await act(async () => {
      host.querySelector('form').dispatchEvent(
        new Event('submit', { bubbles: true, cancelable: true })
      )
      await Promise.resolve()
    })

    expect(consumerSyncScheduleApi.save).toHaveBeenCalledWith(
      expect.objectContaining({ enabled: true })
    )
    expect(host.textContent).toContain('initial sync has been queued')
    expect(host.textContent).toContain('Sync queued. Waiting for the job to start')
  })

  it('lets the user configure a two-minute repeat interval', async () => {
    await act(async () => {
      root.render(createElement(ConsumerSyncSchedulerPage))
      await Promise.resolve()
    })

    await act(async () => {
      const frequency = host.querySelector('#consumer-sync-frequency')
      frequency.value = 'Interval'
      frequency.dispatchEvent(new Event('change', { bubbles: true }))
    })

    const intervalInput = host.querySelector('#consumer-sync-interval')
    const setValue = Object.getOwnPropertyDescriptor(
      window.HTMLInputElement.prototype,
      'value'
    ).set
    await act(async () => {
      setValue.call(intervalInput, '2')
      intervalInput.dispatchEvent(new Event('input', { bubbles: true }))
      intervalInput.dispatchEvent(new Event('change', { bubbles: true }))
      host.querySelector('form').dispatchEvent(
        new Event('submit', { bubbles: true, cancelable: true })
      )
      await Promise.resolve()
    })

    expect(consumerSyncScheduleApi.save).toHaveBeenCalledWith(
      expect.objectContaining({
        scheduleType: 'Interval',
        scheduleInterval: 2,
        intervalUnit: 'Minutes'
      })
    )
    expect(host.textContent).toContain('every 2 minutes')
  })

  it('lets the user configure a monthly run on the last day', async () => {
    await act(async () => {
      root.render(createElement(ConsumerSyncSchedulerPage))
      await Promise.resolve()
    })

    await act(async () => {
      const frequency = host.querySelector('#consumer-sync-frequency')
      frequency.value = 'Monthly'
      frequency.dispatchEvent(new Event('change', { bubbles: true }))
    })

    await act(async () => {
      const day = host.querySelector('#consumer-sync-month-day')
      day.value = '0'
      day.dispatchEvent(new Event('change', { bubbles: true }))
      host.querySelector('form').dispatchEvent(
        new Event('submit', { bubbles: true, cancelable: true })
      )
      await Promise.resolve()
    })

    expect(consumerSyncScheduleApi.save).toHaveBeenCalledWith(
      expect.objectContaining({
        scheduleType: 'Monthly',
        monthlyDay: 0
      })
    )
    expect(host.textContent).toContain('monthly on the last day')
  })
})
