'use client'

import { AdminShell } from 'app/components/AdminShell'
import { CustomersScreen } from 'app/features/customers/screen'

export default function Page() {
  return (
    <AdminShell
      title="Müşteriler"
      subtitle="İçe aktarılan müşteri kayıtlarını arayın"
    >
      <CustomersScreen />
    </AdminShell>
  )
}
