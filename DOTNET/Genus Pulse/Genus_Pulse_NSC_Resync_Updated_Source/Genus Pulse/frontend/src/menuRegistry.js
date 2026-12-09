import {
  LayoutDashboard,
  Gauge,
  Users,
  ShieldCheck,
  ArrowLeftRight,
  Send,
  PackageCheck,
  FileBarChart,
  Clock,
  ScrollText,
  Terminal
} from 'lucide-react'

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
    key:                'nscresync',
    label:              'NSC Resync to WFM',
    route:              '/nsc-resync',
    icon:               ArrowLeftRight,
    end:                false,
    requiredPermission: 'nsc:resync:read',
  },
  {
  key: 'nscubs',
  label: 'NSC Repush to UBS',
  route: '/nsc-ubs',
  icon: Send,
  end: false,
  requiredPermission: 'nsc:ubs:read',
  },
{
  key: 'meterinventory',
  label: 'Meter Status to Inventory',
  route: '/meter-inventory',
  icon: PackageCheck,
  end: false,
  requiredPermission: 'meterinventory:read',
},
  {
    key: 'reports',
    label: 'Exceptional Reports',
    route: '/reports/consumer-exception',
    icon: FileBarChart,
    end: false,
    requiredPermission: 'reports:read',
  },
  {
    key: 'consumerscheduler',
    label: 'Consumer Sync Scheduler',
    route: '/consumer-sync-scheduler',
    icon: Clock,
    end: false,
    requiredPermission: 'reports:schedule',
  },
  {
    key: 'audit',
    label: 'Audit Log',
    route: '/audit-log',
    icon: ScrollText,
    end: false,
    requiredPermission: 'audit:read',
  },
  {
    key: 'logs',
    label: 'System Logs',
    route: '/system-logs',
    icon: Terminal,
    end: false,
    requiredPermission: 'logs:read',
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

export const MENU_SECTIONS = [
  { label: 'Overview', keys: ['dashboard'] },
  { label: 'Operations', keys: ['metertracker', 'nscresync', 'nscubs', 'meterinventory', 'reports'] },
  { label: 'Scheduler', keys: ['consumerscheduler'] },
  { label: 'Administration', keys: ['users', 'roles'] },
  { label: 'Audit & Logs', keys: ['audit', 'logs'] },
]

/** Returns only the menu items the user is allowed to see */
export function getAllowedMenus(permissions = []) {
  return MENU_REGISTRY.filter(m => permissions.includes(m.requiredPermission))
}

export function getAllowedMenuSections(permissions = []) {
  const allowedMenus = new Map(getAllowedMenus(permissions).map(item => [item.key, item]))
  return MENU_SECTIONS
    .map(section => ({
      ...section,
      items: section.keys.map(key => allowedMenus.get(key)).filter(Boolean)
    }))
    .filter(section => section.items.length > 0)
}
