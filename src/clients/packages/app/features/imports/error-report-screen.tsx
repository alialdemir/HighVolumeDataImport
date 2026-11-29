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
      return 'Validation'
    case ImportErrorType.Duplicate:
      return 'Duplicate'
    case ImportErrorType.Parse:
      return 'Parsing'
    case ImportErrorType.Database:
      return 'Database'
    case ImportErrorType.Unexpected:
      return 'Unexpected'
    default:
      return 'Unknown'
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
          Back
        </Button>
        <Button
          bg="$blue10"
          disabled={downloading}
          onPress={() => void download()}
        >
          <SizableText color="#fff">{downloading ? 'Preparing…' : 'Download CSV'}</SizableText>
        </Button>
        <Button
          variant="outlined"
          onPress={() => setShowRaw((current) => !current)}
        >
          {showRaw ? 'Hide raw data' : 'Show raw data'}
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
        Raw data may contain personal information; it is hidden by default.
      </SizableText>

      {query.isPending ? <LoadingView /> : null}
      {query.isError ? (
        <ErrorView
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      ) : null}
      {query.data?.items.length === 0 ? (
        <SizableText color="$color10">No errors recorded for this import.</SizableText>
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
            <SizableText fontWeight="600">Row {error.rowNumber}</SizableText>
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
