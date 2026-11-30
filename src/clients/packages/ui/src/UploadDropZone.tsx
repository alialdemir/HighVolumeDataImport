'use client'

import { YStack } from 'tamagui'
import type { DragEvent, ReactNode } from 'react'
import { useState } from 'react'
import type { DroppedFile } from './upload-types'

// Default web implementation. Platform bundlers prefer `.web.tsx` / `.native.tsx`.
export function UploadDropZone({
  onFiles,
  children,
}: {
  onFiles?: (file: DroppedFile) => void
  children: ReactNode
}) {
  const [active, setActive] = useState(false)

  const handleDrop = (event: DragEvent<HTMLDivElement>) => {
    event.preventDefault()
    setActive(false)
    const file = event.dataTransfer.files?.[0]
    if (file) {
      onFiles?.({ file, name: file.name, size: file.size, type: file.type })
    }
  }

  return (
    <YStack
      onDragOver={(event: DragEvent<HTMLDivElement>) => {
        event.preventDefault()
        setActive(true)
      }}
      onDragLeave={() => setActive(false)}
      onDrop={handleDrop}
      borderWidth={active ? 2 : 0}
      borderColor="$blue10"
      borderRadius="$4"
      p={active ? '$3' : 0}
    >
      {children}
    </YStack>
  )
}
