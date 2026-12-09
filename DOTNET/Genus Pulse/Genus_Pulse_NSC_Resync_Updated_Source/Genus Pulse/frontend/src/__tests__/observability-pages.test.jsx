// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createRoot } from 'react-dom/client'
import { auditEventsApi, systemLogsApi } from '../api/client'
import AuditLogPage from '../pages/AuditLogPage'
import SystemLogsPage from '../pages/SystemLogsPage'

vi.mock('../api/client', () => ({
  auditEventsApi: { get: vi.fn() },
  systemLogsApi: { get: vi.fn() }
}))

globalThis.IS_REACT_ACT_ENVIRONMENT = true

describe('observability pages', () => {
  let host
  let root

  afterEach(async () => {
    if (root) await act(async () => root.unmount())
    host?.remove()
    vi.clearAllMocks()
  })

  it('shows audit fields from the API response', async () => {
    auditEventsApi.get.mockResolvedValue({
      items: [{
        id: 8,
        profileId: 'test-profile',
        eventName: 'api.request.failed',
        moduleName: 'reports',
        userId: 12,
        userName: 'operator',
        userRole: 'Administrator',
        ipAddress: '127.0.0.1',
        deviceInformation: 'Test browser',
        occurredAtUtc: '2026-12-08T12:00:00Z',
        requestId: 'request-1',
        correlationId: 'correlation-1',
        success: false,
        responseStatus: 500,
        exceptionType: 'InvalidOperationException',
        exceptionMessage: 'An unhandled server exception occurred.',
        endpoint: '/api/reports',
        httpMethod: 'GET',
        executionTimeMs: 42,
        serverName: 'api-host'
      }],
      totalCount: 1
    })
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)

    await act(async () => {
      root.render(createElement(AuditLogPage))
      await Promise.resolve()
    })

    expect(host.textContent).toContain('Audit Log')
    expect(host.textContent).toContain('api.request.failed')
    expect(host.textContent).toContain('operator')
    expect(host.textContent).toContain('correlation-1')
    expect(host.textContent).toContain('View fields')
  })

  it('clearly indicates when Loki has not been configured', async () => {
    systemLogsApi.get.mockResolvedValue({
      configured: false,
      message: 'Centralized logs are not configured.',
      items: []
    })
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)

    await act(async () => {
      root.render(createElement(SystemLogsPage))
      await Promise.resolve()
    })

    expect(host.textContent).toContain('System Logs')
    expect(host.textContent).toContain('Centralized logs are not configured.')
    expect(host.textContent).not.toContain('No logs found')
  })
})
