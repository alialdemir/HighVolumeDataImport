'use client'

import { AdminShell } from 'app/components/AdminShell'
import { ErrorReportScreen } from 'app/features/imports/error-report-screen'
import { useParams } from 'solito/navigation'

export default function Page() {
  const params = useParams<{ id: string }>()
  return (
    <AdminShell
      title="Error Report"
      subtitle={params.id}
    >
      <ErrorReportScreen id={params.id} />
    </AdminShell>
  )
}
