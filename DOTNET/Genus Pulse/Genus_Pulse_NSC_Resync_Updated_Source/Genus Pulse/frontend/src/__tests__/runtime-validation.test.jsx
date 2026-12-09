// Runtime validation coverage for global theme application and loading feedback.
// @vitest-environment jsdom
import { act, createElement } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import axios from 'axios'
import { createRoot } from 'react-dom/client'
import { MemoryRouter } from 'react-router-dom'
import App from '../App'
import DatabaseLoading from '../components/DatabaseLoading'
import LoginPage from '../pages/LoginPage'
import NscUbsPage from '../pages/NscUbsPage'
import { useAuthStore } from '../store/authStore'
import { useThemeStore } from '../store/themeStore'

globalThis.IS_REACT_ACT_ENVIRONMENT = true

function updateControlledValue(element, value, eventName) {
  const prototype = element instanceof HTMLSelectElement
    ? HTMLSelectElement.prototype
    : HTMLInputElement.prototype
  Object.getOwnPropertyDescriptor(prototype, 'value').set.call(element, value)
  element.dispatchEvent(new Event(eventName, { bubbles: true }))
}

describe('shared app presentation', () => {
  let host
  let root

  beforeEach(() => {
    localStorage.clear()
    useAuthStore.setState({
      token: null,
      username: null,
      fullName: null,
      role: null,
      permissions: [],
      mustChangePassword: false,
      selectedProfile: null
    })
    vi.spyOn(axios, 'get').mockResolvedValue({
      data: {
        profiles: [
          { id: 'local', projectName: 'Local', targetEnvironment: 'Development', isConfigured: true },
          { id: 'tn-32-prod', projectName: 'TN-32', targetEnvironment: 'Production', isConfigured: true }
        ],
        defaultProfileId: 'local'
      }
    })
    useThemeStore.setState({ themeKey: 'emerald', mode: 'light' })
    host = document.createElement('div')
    document.body.appendChild(host)
    root = createRoot(host)
  })

  afterEach(async () => {
    if (root) {
      await act(async () => root.unmount())
    }
    host?.remove()
    document.documentElement.removeAttribute('data-color-mode')
    document.documentElement.removeAttribute('data-theme-key')
    document.documentElement.style.removeProperty('--app-accent')
    document.documentElement.style.removeProperty('--app-accent-hover')
    document.documentElement.style.removeProperty('--app-accent-soft')
    document.documentElement.style.removeProperty('--app-accent-foreground')
    vi.restoreAllMocks()
  })

  it('applies the persisted palette and color mode across app routes', async () => {
    useThemeStore.getState().setTheme('ocean')
    useThemeStore.getState().setMode('dark')

    await act(async () => root.render(createElement(App)))

    expect(document.documentElement.dataset.colorMode).toBe('dark')
    expect(document.documentElement.dataset.themeKey).toBe('ocean')
    expect(document.documentElement.style.getPropertyValue('--app-accent')).toBe('#0284c7')
  })

  it('announces database loading accessibly with a status message', async () => {
    await act(async () => root.render(createElement(DatabaseLoading, { message: 'Loading users' })))

    const status = host.querySelector('[role="status"]')
    expect(status?.getAttribute('aria-busy')).toBe('true')
    expect(status?.textContent).toContain('Loading users')
  })

  it('sends the selected project profile with the login request', async () => {
    const loginResponse = {
      data: {
        data: {
          token: 'signed-token',
          fullName: 'Test User',
          role: 'Administrator',
          mustChangePassword: false,
          permissions: ['dashboard:read']
        }
      }
    }
    const post = vi.spyOn(axios, 'post').mockResolvedValue(loginResponse)

    await act(async () => {
      root.render(createElement(MemoryRouter, null, createElement(LoginPage)))
      await Promise.resolve()
    })

    const profileSelect = host.querySelector('#database-profile')
    expect(profileSelect.value).toBe('local')
    expect(post).not.toHaveBeenCalledWith(
      expect.stringMatching(/\/api\/database-profiles\/.*\/initialize$/),
      expect.anything(),
      expect.anything()
    )
    await act(async () => {
      updateControlledValue(profileSelect, 'tn-32-prod', 'change')
      await Promise.resolve()
    })
    const inputs = host.querySelectorAll('input')
    await act(async () => {
      updateControlledValue(inputs[0], 'operator', 'input')
      updateControlledValue(inputs[1], 'password', 'input')
    })
    await act(async () => {
      host.querySelector('form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }))
      await Promise.resolve()
    })

    expect(post).toHaveBeenCalledWith(
      '/api/auth/login',
      { username: 'operator', password: 'password' },
      {
        headers: expect.objectContaining({
          'X-Database-Profile': 'tn-32-prod',
          'X-Correlation-ID': expect.any(String)
        })
      }
    )
    expect(useAuthStore.getState().selectedProfile.id).toBe('tn-32-prod')
  })

  it('shows unconfigured profiles but prevents selecting them', async () => {
    axios.get.mockResolvedValueOnce({
      data: {
        profiles: [
          { id: 'tn-32-prod', projectName: 'TN-32', targetEnvironment: 'Production', isConfigured: false }
        ],
        defaultProfileId: null
      }
    })

    await act(async () => {
      root.render(createElement(MemoryRouter, null, createElement(LoginPage)))
      await Promise.resolve()
    })

    const profileSelect = host.querySelector('#database-profile')
    const profileOption = profileSelect.querySelector('option[value="tn-32-prod"]')
    expect(profileOption.disabled).toBe(true)
    expect(profileOption.textContent).toContain('Not configured')
    expect(host.textContent).toContain('No project environments are available.')
  })

  it('uses the shared theme for the disabled zero-selection repush button', async () => {
    await act(async () => root.render(createElement(NscUbsPage)))

    const repushButton = [...host.querySelectorAll('button')]
      .find(button => button.textContent.includes('Repush selected (0)'))

    expect(repushButton?.disabled).toBe(true)
    expect(repushButton?.style.background).toBe('var(--app-accent)')
    expect(repushButton?.style.color).toBe('var(--app-accent-foreground)')
  })
})
