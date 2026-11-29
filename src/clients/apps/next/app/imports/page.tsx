'use client'

import { AdminShell } from 'app/components/AdminShell'
import { HistoryScreen } from 'app/features/imports/history-screen'

export default function Page() {
  return (
    <AdminShell
      title="Import Geçmişi"
      subtitle="Durum, tarih ve dosya adına göre filtreleyin"
    >
      <HistoryScreen />
    </AdminShell>
  )
}
