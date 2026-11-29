'use client'

import { Button, Card, Paragraph, SizableText, Spinner, XStack, YStack } from '@my/ui'
import { useState } from 'react'
import { useUploadImport } from '../../api/hooks'
import type { UploadFile } from '../../api/types'
import { ErrorView } from '../../components/StateViews'
import { errorMessage, formatBytes } from '../../lib/format'
import { validateCsvFile } from '../../lib/upload'

export function UploadScreen({
  file,
  onSelectFile,
  onUploaded,
}: {
  file: UploadFile | null
  onSelectFile: () => void
  onUploaded: (importId: string) => void
}) {
  const upload = useUploadImport()
  const [uploadedId, setUploadedId] = useState<string | null>(null)
  const validationError = file ? validateCsvFile(file) : null
  const requestError = upload.isError ? errorMessage(upload.error) : null

  const submit = async () => {
    if (!file || validationError || upload.isPending) return
    setUploadedId(null)
    try {
      const result = await upload.mutateAsync(file)
      setUploadedId(result.importId)
      onUploaded(result.importId)
    } catch {
      // The mutation exposes the API error for the user below.
    }
  }

  return (
    <YStack gap="$4">
      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
        gap="$3"
      >
        <YStack gap="$1">
          <SizableText fontWeight="600">1. CSV dosyasını seçin</SizableText>
          <Paragraph
            size="$2"
            color="$color10"
          >
            Yalnızca .csv dosyaları kabul edilir. En büyük dosya boyutu 512 MiB'dır.
          </Paragraph>
        </YStack>
        <XStack
          gap="$2"
          flexWrap="wrap"
          items="center"
        >
          <Button
            onPress={onSelectFile}
            disabled={upload.isPending}
          >
            Dosya seç
          </Button>
          {file ? (
            <YStack
              gap="$1"
              flex={1}
              minWidth={200}
            >
              <SizableText>{file.name}</SizableText>
              <SizableText
                size="$2"
                color="$color10"
              >
                {formatBytes(file.size)}
                {file.type ? ` · ${file.type}` : ''}
              </SizableText>
            </YStack>
          ) : (
            <SizableText color="$color10">Henüz dosya seçilmedi.</SizableText>
          )}
        </XStack>
        {validationError ? (
          <SizableText
            color="$red10"
            size="$2"
          >
            {validationError}
          </SizableText>
        ) : null}
      </Card>

      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
        gap="$3"
      >
        <YStack gap="$1">
          <SizableText fontWeight="600">2. Yüklemeyi başlatın</SizableText>
          <Paragraph
            size="$2"
            color="$color10"
          >
            Dosya seçildiğinde backend doğrulaması yapılır ve işlem kuyruğa alınır.
          </Paragraph>
        </YStack>
        {upload.isPending ? (
          <XStack
            gap="$2"
            items="center"
          >
            <Spinner size="small" />
            <SizableText color="$color10">Yükleme sürüyor…</SizableText>
          </XStack>
        ) : null}
        {requestError ? <ErrorView error={new Error(requestError)} /> : null}
        {uploadedId ? (
          <YStack gap="$1">
            <SizableText
              color="$green10"
              fontWeight="600"
            >
              Yükleme kuyruğa alındı.
            </SizableText>
            <SizableText size="$2">Import ID: {uploadedId}</SizableText>
          </YStack>
        ) : null}
        <Button
          bg="$blue10"
          disabled={!file || Boolean(validationError) || upload.isPending}
          onPress={() => void submit()}
        >
          <SizableText color="$color0">Import oluştur</SizableText>
        </Button>
      </Card>
    </YStack>
  )
}
