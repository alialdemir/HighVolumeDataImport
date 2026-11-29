'use client'

import { Button, Card, Separator, SizableText, XStack, YStack } from '@my/ui'
import { useState } from 'react'
import { useAppRouter } from 'app/navigation/use-app-router'
import { useImportErrors } from '../../api/hooks'
import type { ApiClient } from '../../api/client'
import { ImportErrorType } from '../../api/types'
import { useApi } from '../../provider/ApiProvider'
import { Pagination } from '../../components/Pagination'
import { ErrorView, LoadingView } from '../../components/StateViews'
import { errorMessage, formatDateTime } from '../../lib/format'
import { downloadErrorReport } from './download-error-report'

const PAGE_SIZE = 20

function errorTypeLabel(type: ImportErrorType): string {
  switch (type) {
    case ImportErrorType.Validation:
      return 'Doğrulama'
    case ImportErrorType.Duplicate:
      return 'Duplicate'
    case ImportErrorType.Parse:
      return 'Ayrıştırma'
    case ImportErrorType.Database:
      return 'Veritabanı'
    case ImportErrorType.Unexpected:
      return 'Beklenmeyen'
    default:
      return 'Bilinmiyor'
  }
}

export function ErrorReportScreen({ id }: { id: string }) {
  const router = useAppRouter()
  const api: ApiClient = useApi()
  const [page, setPage] = useState(1)
  const [showRaw, setShowRaw] = useState(false)
  const [downloadError, setDownloadError] = useState<string | null>(null)
  const [downloading, setDownloading] = useState(false)
  const query = useImportErrors(id, { page, pageSize: PAGE_SIZE })

  const download = async () => {
    setDownloading(true)
    setDownloadError(null)
    try {
      await downloadErrorReport(id, api)
    } catch (error) {
      setDownloadError(errorMessage(error))
    } finally {
      setDownloading(false)
    }
  }

  return (
    <YStack gap="$4">
      <XStack
        gap="$2"
        flexWrap="wrap"
      >
        <Button
          variant="outlined"
          onPress={() => router.back()}
        >
          Geri
        </Button>
        <Button
          bg="$blue10"
          disabled={downloading}
          onPress={() => void download()}
        >
          <SizableText color="#fff">{downloading ? 'Hazırlanıyor…' : 'CSV indir'}</SizableText>
        </Button>
        <Button
          variant="outlined"
          onPress={() => setShowRaw((current) => !current)}
        >
          {showRaw ? 'Ham veriyi gizle' : 'Ham veriyi göster'}
        </Button>
      </XStack>

      {downloadError ? (
        <SizableText
          size="$2"
          color="$red10"
        >
          {downloadError}
        </SizableText>
      ) : null}
      <SizableText
        size="$2"
        color="$color10"
      >
        Ham veri kişisel bilgi içerebilir; varsayılan olarak gizlidir.
      </SizableText>

      {query.isPending ? <LoadingView /> : null}
      {query.isError ? (
        <ErrorView
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      ) : null}
      {query.data?.items.length === 0 ? (
        <SizableText color="$color10">Bu import için kayıtlı hata yok.</SizableText>
      ) : null}

      {query.data?.items.map((error) => (
        <Card
          key={error.id}
          borderWidth={1}
          borderColor="$borderColor"
          p="$3"
          gap="$2"
        >
          <XStack
            gap="$3"
            flexWrap="wrap"
            items="center"
          >
            <SizableText fontWeight="600">Satır {error.rowNumber}</SizableText>
            <SizableText
              size="$2"
              color="$color10"
            >
              {errorTypeLabel(error.errorType)}
            </SizableText>
            <SizableText
              size="$2"
              color="$red10"
            >
              {error.errorCode}
            </SizableText>
            <SizableText
              size="$2"
              color="$color10"
            >
              {formatDateTime(error.createdAt)}
            </SizableText>
          </XStack>
          <Separator />
          <SizableText size="$2">{error.errorMessage}</SizableText>
          {showRaw && error.rawData ? (
            <SizableText
              size="$1"
              color="$color10"
            >
              {error.rawData}
            </SizableText>
          ) : null}
        </Card>
      ))}

      {query.data ? (
        <Pagination
          page={query.data.page}
          pageSize={query.data.pageSize}
          totalCount={query.data.totalCount}
          onChange={setPage}
        />
      ) : null}
    </YStack>
  )
}
