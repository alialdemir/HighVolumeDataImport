'use client'

import { AdminShell } from 'app/components/AdminShell'
import { CustomersScreen } from 'app/features/customers/screen'

export default function Page() {
  return (
    <AdminShell
      title="Customers"
      subtitle="Search imported customer records"
    >
      <CustomersScreen />
    </AdminShell>
  )
}
