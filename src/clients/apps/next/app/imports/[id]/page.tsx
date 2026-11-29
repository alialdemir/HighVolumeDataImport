'use client'

import { AdminShell } from 'app/components/AdminShell'
import { ImportDetailScreen } from 'app/features/imports/detail-screen'
import { useParams } from 'solito/navigation'

export default function Page() {
  const params = useParams<{ id: string }>()
  return (
    <AdminShell
      title="Import Detayı"
      subtitle={params.id}
    >
      <ImportDetailScreen id={params.id} />
    </AdminShell>
  )
}
