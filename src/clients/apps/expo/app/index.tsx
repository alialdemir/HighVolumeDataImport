import { AdminShell } from 'app/features/admin-shell'
import { DashboardScreen } from 'app/features/dashboard/screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack } from 'expo-router'

export default function Screen() {
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Dashboard' }} />
      <AdminShell
        title="Dashboard"
        subtitle="Summary of import operations"
      >
        <DashboardScreen />
      </AdminShell>
    </SafeArea>
  )
}
