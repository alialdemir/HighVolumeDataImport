import { AdminShell } from 'app/components/AdminShell'
import { CustomersScreen } from 'app/features/customers/screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack } from 'expo-router'

export default function Screen() {
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Customers' }} />
      <AdminShell
        title="Customers"
        subtitle="Imported records"
      >
        <CustomersScreen />
      </AdminShell>
    </SafeArea>
  )
}
