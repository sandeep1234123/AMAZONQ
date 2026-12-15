import {
  LayoutDashboard,
  Gauge,
  Users,
  ShieldCheck,
  ArrowLeftRight,
  Send,
  PackageCheck,
  FileBarChart,
  Database,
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
    section:            'Overview',
    requiredPermission: 'dashboard:read',
  },
  {
    key:                'metertracker',
    label:              'Meter Number Tracker',
    route:              '/meter-tracker',
    icon:               Gauge,
    end:                false,
    section:            'Operations',
    requiredPermission: 'metertracker:read',
  },
  {
    key:                'nscresync',
    label:              'NSC Resync to WFM',
    route:              '/nsc-resync',
    icon:               ArrowLeftRight,
    end:                false,
    section:            'Operations',
    requiredPermission: 'nsc:resync:read',
  },
  {
  key: 'nscubs',
  label: 'NSC Repush to UBS',
  route: '/nsc-ubs',
  icon: Send,
  end: false,
  section: 'Operations',
  requiredPermission: 'nsc:ubs:read',
  },
{
  key: 'meterinventory',
  label: 'Meter Status to Inventory',
  route: '/meter-inventory',
  icon: PackageCheck,
  end: false,
  section: 'Operations',
  requiredPermission: 'meterinventory:read',
},
  {
    key: 'reports',
    label: 'Exceptional Reports',
    route: '/reports/consumer-exception',
    icon: FileBarChart,
    end: false,
    section: 'Operations',
    requiredPermission: 'reports:read',
  },
  {
    key: 'bulkupdate',
    label: 'Bulk Data Update Management',
    route: '/bulk-update',
    icon: Database,
    end: false,
    section: 'Operations',
    requiredPermission: 'bulkupdate:read',
  },
  {
    key: 'consumerscheduler',
    label: 'Consumer Sync Scheduler',
    route: '/consumer-sync-scheduler',
    icon: Clock,
    end: false,
    section: 'Scheduler',
    requiredPermission: 'reports:schedule',
  },
  {
    key: 'audit',
    label: 'Audit Log',
    route: '/audit-log',
    icon: ScrollText,
    end: false,
    section: 'Audit & Logs',
    requiredPermission: 'audit:read',
  },
  {
    key: 'logs',
    label: 'System Logs',
    route: '/system-logs',
    icon: Terminal,
    end: false,
    section: 'Audit & Logs',
    requiredPermission: 'logs:read',
  },
  {
    key:                'users',
    label:              'Users',
    route:              '/users',
    icon:               Users,
    end:                false,
    section:            'Administration',
    requiredPermission: 'users:read',
  },
  {
    key:                'roles',
    label:              'Roles & Permissions',
    route:              '/roles',
    icon:               ShieldCheck,
    end:                false,
    section:            'Administration',
    requiredPermission: 'roles:read',
  },
  
]

export const MENU_SECTION_ORDER = [
  'Overview',
  'Operations',
  'Scheduler',
  'Administration',
  'Audit & Logs'
]

/** Returns only the menu items the user is allowed to see */
export function getAllowedMenus(permissions = []) {
  return MENU_REGISTRY.filter(m => permissions.includes(m.requiredPermission))
}

export function getAllowedMenuSections(permissions = []) {
  const groupedMenus = new Map()
  for (const item of getAllowedMenus(permissions)) {
    const section = item.section || 'More'
    const items = groupedMenus.get(section) ?? []
    items.push(item)
    groupedMenus.set(section, items)
  }

  const sectionOrder = [
    ...MENU_SECTION_ORDER,
    ...[...groupedMenus.keys()].filter(section => !MENU_SECTION_ORDER.includes(section))
  ]
  return sectionOrder
    .filter(label => groupedMenus.has(label))
    .map(label => ({ label, items: groupedMenus.get(label) }))
}
