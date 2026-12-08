import { LayoutDashboard, Gauge, Users, ShieldCheck } from 'lucide-react'

/**
 * MENU REGISTRY — single source of truth.
 * Sidebar, route guards, and dashboard cards are all generated from this.
 * A menu is visible only when the user holds its requiredPermission.
 */
export const MENU_REGISTRY = [
  {
    key:                'dashboard',
    label:              'Dashboard',
    route:              '/',
    icon:               LayoutDashboard,
    end:                true,
    requiredPermission: 'dashboard:read',
  },
  {
    key:                'metertracker',
    label:              'Meter Number Tracker',
    route:              '/meter-tracker',
    icon:               Gauge,
    end:                false,
    requiredPermission: 'metertracker:read',
  },
  {
    key:                'users',
    label:              'Users',
    route:              '/users',
    icon:               Users,
    end:                false,
    requiredPermission: 'users:read',
  },
  {
    key:                'roles',
    label:              'Roles & Permissions',
    route:              '/roles',
    icon:               ShieldCheck,
    end:                false,
    requiredPermission: 'roles:read',
  },
]

/** Returns only the menu items the user is allowed to see */
export function getAllowedMenus(permissions = []) {
  return MENU_REGISTRY.filter(m => permissions.includes(m.requiredPermission))
}
