import type { UploadFile } from 'app/api/types'
import { AdminShell } from 'app/components/AdminShell'
import { UploadDropZone } from 'app/components/UploadDropZone'
import { UploadScreen } from 'app/features/imports/upload-screen'
import { SafeArea } from 'app/provider/safe-area'
import * as DocumentPicker from 'expo-document-picker'
import { Stack, useRouter } from 'expo-router'
import { useState } from 'react'

export default function Screen() {
  const router = useRouter()
  const [file, setFile] = useState<UploadFile | null>(null)

  const chooseFile = async () => {
    const result = await DocumentPicker.getDocumentAsync({
      type: ['text/csv', 'application/vnd.ms-excel', 'application/csv'],
      copyToCacheDirectory: false,
    })
    if (result.canceled) return
    const asset = result.assets?.[0]
    if (!asset) return
    setFile({
      uri: asset.uri,
      name: asset.name ?? 'customers.csv',
      size: asset.size ?? 0,
      type: asset.mimeType ?? undefined,
    })
  }

  return (
    <SafeArea style={{ flex: 1 }}>
      <Stack.Screen options={{ title: 'CSV Upload' }} />
      <AdminShell
        title="CSV Upload"
        subtitle="Choose a CSV from your device"
      >
        <UploadDropZone>
          <UploadScreen
            file={file}
            onSelectFile={() => void chooseFile()}
            onUploaded={(importId) => router.push(`/imports/${importId}`)}
          />
        </UploadDropZone>
      </AdminShell>
    </SafeArea>
  )
}
