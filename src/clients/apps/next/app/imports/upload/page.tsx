'use client'

import type { UploadFile } from 'app/api/types'
import { AdminShell } from 'app/components/AdminShell'
import { UploadDropZone } from 'app/components/UploadDropZone'
import { UploadScreen } from 'app/features/imports/upload-screen'
import { useRouter } from 'solito/navigation'
import { useState } from 'react'

export default function Page() {
  const router = useRouter()
  const [file, setFile] = useState<UploadFile | null>(null)

  const chooseFile = () => {
    const input = document.createElement('input')
    input.type = 'file'
    input.accept = '.csv,text/csv'
    input.onchange = () => {
      const selected = input.files?.[0]
      if (selected) {
        setFile({ file: selected, name: selected.name, size: selected.size, type: selected.type })
      }
    }
    input.click()
  }

  return (
    <AdminShell
      title="CSV Upload"
      subtitle="Yeni bir müşteri içe aktarma işlemi oluşturun"
    >
      <UploadDropZone onFiles={setFile}>
        <UploadScreen
          file={file}
          onSelectFile={chooseFile}
          onUploaded={(importId) => router.push(`/imports/${importId}`)}
        />
      </UploadDropZone>
    </AdminShell>
  )
}
