'use client'

import { AdminShell } from 'app/components/AdminShell'
import { DashboardScreen } from 'app/features/dashboard/screen'

export default function Page() {
  return (
    <AdminShell
      title="Dashboard"
      subtitle="Real-time summary of imports"
    >
      <DashboardScreen />
    </AdminShell>
  )
}
