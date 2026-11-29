import { AdminShell } from 'app/components/AdminShell'
import { CustomersScreen } from 'app/features/customers/screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack } from 'expo-router'

export default function Screen() {
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Müşteriler' }} />
      <AdminShell
        title="Müşteriler"
        subtitle="İçe aktarılan kayıtlar"
      >
        <CustomersScreen />
      </AdminShell>
    </SafeArea>
  )
}
