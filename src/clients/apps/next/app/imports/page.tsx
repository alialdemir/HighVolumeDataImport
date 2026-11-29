'use client'

import { AdminShell } from 'app/components/AdminShell'
import { HistoryScreen } from 'app/features/imports/history-screen'

export default function Page() {
  return (
    <AdminShell
      title="Import History"
      subtitle="Filter by status, date, and file name"
    >
      <HistoryScreen />
    </AdminShell>
  )
}
