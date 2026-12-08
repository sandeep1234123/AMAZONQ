import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import axios from 'axios'

export const useAuthStore = create(
  persist(
    (set) => ({
      token: null,
      username: null,
      fullName: null,
      role: null,
      mustChangePassword: false,
      login: async (username, password) => {
        const { data } = await axios.post('/api/auth/login', { username, password })
        const { token, fullName, role, mustChangePassword } = data.data
        set({ token, username, fullName, role, mustChangePassword })
      },
      setAuth: (token, username, fullName, role, mustChangePassword) =>
        set({ token, username, fullName, role, mustChangePassword }),
      logout: () => set({ token: null, username: null, fullName: null, role: null, mustChangePassword: false })
    }),
    { name: 'genuspulse-auth' }
  )
)
