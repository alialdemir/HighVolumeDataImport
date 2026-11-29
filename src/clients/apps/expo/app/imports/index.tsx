import { AdminShell } from 'app/components/AdminShell'
import { HistoryScreen } from 'app/features/imports/history-screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack } from 'expo-router'

export default function Screen() {
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Import History' }} />
      <AdminShell
        title="Import History"
        subtitle="Filter and track imports"
      >
        <HistoryScreen />
      </AdminShell>
    </SafeArea>
  )
}
