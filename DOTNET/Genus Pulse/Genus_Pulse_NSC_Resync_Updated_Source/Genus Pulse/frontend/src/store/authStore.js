import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import axios from 'axios'
import { createCorrelationId } from '../api/correlationId'

export const useAuthStore = create(
  persist(
    (set, get) => ({
      token:             null,
      username:          null,
      fullName:          null,
      role:              null,
      permissions:       [],   // list of permission keys from JWT
      mustChangePassword: false,
      selectedProfile:   null,

      login: async (username, password, profile) => {
        const { data } = await axios.post('/api/auth/login', { username, password }, {
          headers: {
            'X-Database-Profile': profile.id,
            'X-Correlation-ID': createCorrelationId()
          }
        })
        const { token, fullName, role, mustChangePassword, permissions } = data.data
        set({
          token,
          username,
          fullName,
          role,
          mustChangePassword,
          permissions: permissions ?? [],
          selectedProfile: {
            id: profile.id,
            projectName: profile.projectName,
            targetEnvironment: profile.targetEnvironment
          }
        })
      },

      logout: () => set({
        token: null, username: null, fullName: null,
        role: null, permissions: [], mustChangePassword: false, selectedProfile: null
      }),

      hasPermission: (key) => {
        const { permissions, role } = get()
        if (role === 'Administrator') return true
        return permissions.includes(key)
      },
    }),
    { name: 'genuspulse-auth' }
  )
)
