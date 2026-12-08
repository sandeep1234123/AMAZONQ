import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import axios from 'axios'

export const useAuthStore = create(
  persist(
    (set, get) => ({
      token:             null,
      username:          null,
      fullName:          null,
      role:              null,
      permissions:       [],   // list of permission keys from JWT
      mustChangePassword: false,

      login: async (username, password) => {
        const { data } = await axios.post('/api/auth/login', { username, password })
        const { token, fullName, role, mustChangePassword, permissions } = data.data
        set({ token, username, fullName, role, mustChangePassword, permissions: permissions ?? [] })
      },

      logout: () => set({
        token: null, username: null, fullName: null,
        role: null, permissions: [], mustChangePassword: false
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
