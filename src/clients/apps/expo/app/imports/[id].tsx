import { AdminShell } from 'app/components/AdminShell'
import { ImportDetailScreen } from 'app/features/imports/detail-screen'
import { SafeArea } from 'app/provider/safe-area'
import { Stack, useLocalSearchParams } from 'expo-router'

export default function Screen() {
  const { id } = useLocalSearchParams<{ id: string }>()
  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'Import Details' }} />
      <AdminShell
        title="Import Details"
        subtitle={id}
      >
        <ImportDetailScreen id={id} />
      </AdminShell>
    </SafeArea>
  )
}
