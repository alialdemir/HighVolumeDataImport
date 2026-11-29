import { AdminShell } from 'app/components/AdminShell'
import { HistoryScreen } from 'app/features/imports/history-screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack } from 'expo-router'

export default function Screen() {
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Import Geçmişi' }} />
      <AdminShell
        title="Import Geçmişi"
        subtitle="İşlemleri filtreleyin ve takip edin"
      >
        <HistoryScreen />
      </AdminShell>
    </SafeArea>
  )
}
