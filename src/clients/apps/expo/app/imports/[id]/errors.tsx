import { AdminShell } from 'app/components/AdminShell'
import { ErrorReportScreen } from 'app/features/imports/error-report-screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack, useLocalSearchParams } from 'expo-router'

export default function Screen() {
  const { id } = useLocalSearchParams<{ id: string }>()
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Hata Raporu' }} />
      <AdminShell
        title="Hata Raporu"
        subtitle={id}
      >
        <ErrorReportScreen id={id} />
      </AdminShell>
    </SafeArea>
  )
}
