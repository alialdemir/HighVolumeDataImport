'use client'

import {
  Button,
  Card,
  Dialog,
  Paragraph,
  Progress,
  Separator,
  SizableText,
  XStack,
  YStack,
} from '@my/ui'
import { useState } from 'react'
import type { ReactNode } from 'react'
import { useAppRouter } from 'app/navigation/use-app-router'
import { useCancelImport, useImport, useImportSummary, useRetryImport } from '../../api/hooks'
import { isActiveImportStatus } from '../../api/types'
import { ErrorView, LoadingView } from '../../components/StateViews'
import { StatusBadge } from '../../components/StatusBadge'
import {
  errorMessage,
  formatBytes,
  formatDateTime,
  formatDuration,
  formatNumber,
  formatRate,
} from '../../lib/format'

function InfoRow({ label, value }: { label: string; value: ReactNode }) {
  return (
    <XStack
      justify="space-between"
      gap="$3"
      flexWrap="wrap"
      py="$1"
    >
      <SizableText
        size="$2"
        color="$color10"
      >
        {label}
      </SizableText>
      <SizableText
        size="$2"
        fontWeight="600"
      >
        {value}
      </SizableText>
    </XStack>
  )
}

export function ImportDetailScreen({ id }: { id: string }) {
  const router = useAppRouter()
  const importQuery = useImport(id)
  const summaryQuery = useImportSummary(id)
  const retry = useRetryImport()
  const cancel = useCancelImport()
  const [pendingAction, setPendingAction] = useState<'retry' | 'cancel' | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [actionSuccess, setActionSuccess] = useState<string | null>(null)

  if (importQuery.isPending) return <LoadingView label="Import detayı alınıyor…" />
  if (importQuery.isError) {
    return (
      <ErrorView
        error={importQuery.error}
        onRetry={() => void importQuery.refetch()}
      />
    )
  }

  const job = importQuery.data
  const summary = summaryQuery.data
  const active = isActiveImportStatus(job.status)
  const action = pendingAction === 'retry' ? retry : cancel
  const actionLabel = pendingAction === 'retry' ? 'Yeniden dene' : 'İptal et'

  const openAction = (next: 'retry' | 'cancel') => {
    setActionError(null)
    setActionSuccess(null)
    setPendingAction(next)
  }

  const confirm = async () => {
    setActionError(null)
    try {
      await action.mutateAsync(id)
      setActionSuccess(
        pendingAction === 'retry' ? 'Yeniden deneme kuyruğa alındı.' : 'İptal talebi gönderildi.'
      )
      setPendingAction(null)
    } catch (error) {
      setActionError(errorMessage(error))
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
          variant="outlined"
          onPress={() => router.push(`/imports/${id}/errors`)}
        >
          Hata raporu
        </Button>
        {active ? (
          <Button
            bg="$blue10"
            disabled={cancel.isPending}
            onPress={() => openAction('cancel')}
          >
            <SizableText color="#fff">İşlemi iptal et</SizableText>
          </Button>
        ) : (
          <Button
            bg="$blue10"
            disabled={retry.isPending}
            onPress={() => openAction('retry')}
          >
            <SizableText color="#fff">Yeniden dene</SizableText>
          </Button>
        )}
      </XStack>

      {actionSuccess ? (
        <SizableText
          color="$green10"
          size="$2"
        >
          {actionSuccess}
        </SizableText>
      ) : null}

      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
        gap="$3"
      >
        <XStack
          items="center"
          justify="space-between"
          gap="$3"
          flexWrap="wrap"
        >
          <YStack
            gap="$1"
            flex={1}
            minWidth={200}
          >
            <SizableText fontWeight="700">{job.fileName}</SizableText>
            <SizableText
              size="$2"
              color="$color10"
            >
              {id}
            </SizableText>
          </YStack>
          <StatusBadge status={job.status} />
        </XStack>
        <Separator />
        <InfoRow
          label="Dosya boyutu"
          value={formatBytes(job.fileSize)}
        />
        <InfoRow
          label="Oluşturulma"
          value={formatDateTime(job.createdAt)}
        />
        <InfoRow
          label="Başlangıç"
          value={formatDateTime(job.startedAt)}
        />
        <InfoRow
          label="Bitiş"
          value={formatDateTime(job.completedAt)}
        />
        {job.errorMessage ? (
          <SizableText
            size="$2"
            color="$red10"
          >
            {job.errorMessage}
          </SizableText>
        ) : null}
      </Card>

      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
        gap="$3"
      >
        <XStack
          items="center"
          justify="space-between"
        >
          <SizableText fontWeight="700">İlerleme</SizableText>
          <SizableText
            size="$2"
            color="$color10"
          >
            %{Math.round(summary?.progressPercent ?? 0)}
          </SizableText>
        </XStack>
        {summaryQuery.isPending ? <LoadingView /> : null}
        {summaryQuery.isError ? (
          <ErrorView
            error={summaryQuery.error}
            onRetry={() => void summaryQuery.refetch()}
          />
        ) : null}
        <Progress
          value={Math.max(0, Math.min(100, summary?.progressPercent ?? 0))}
          size="$6"
        >
          <Progress.Indicator bg="$blue10" />
        </Progress>
        <XStack
          gap="$3"
          flexWrap="wrap"
        >
          <SizableText size="$2">Toplam: {formatNumber(job.totalRecords)}</SizableText>
          <SizableText size="$2">İşlenen: {formatNumber(job.processedRecords)}</SizableText>
          <SizableText size="$2">Batch: {formatNumber(job.currentBatch)}</SizableText>
        </XStack>
        <Separator />
        <InfoRow
          label="Süre"
          value={formatDuration(summary?.durationSeconds)}
        />
        <InfoRow
          label="Hız"
          value={formatRate(summary?.recordsPerSecond)}
        />
        <InfoRow
          label="Başarılı"
          value={formatNumber(job.successfulRecords)}
        />
        <InfoRow
          label="Hatalı"
          value={formatNumber(job.failedRecords)}
        />
        <InfoRow
          label="Duplicate"
          value={formatNumber(job.duplicateRecords)}
        />
        {summary?.errorMessage ? (
          <Paragraph
            size="$2"
            color="$red10"
          >
            {summary.errorMessage}
          </Paragraph>
        ) : null}
      </Card>

      <Dialog
        open={pendingAction !== null}
        onOpenChange={(open) => {
          if (!open) setPendingAction(null)
        }}
      >
        <Dialog.Portal>
          <Dialog.Overlay bg="$shadow4" />
          <Dialog.Content
            borderWidth={1}
            borderColor="$borderColor"
            bg="$color2"
            p="$5"
            gap="$4"
            maxWidth={420}
          >
            <Dialog.Title>{actionLabel} onaylanıyor</Dialog.Title>
            <Dialog.Description>
              Bu işlem {id} numaralı import için gerçek backend API'sine gönderilecek.
            </Dialog.Description>
            {actionError ? (
              <SizableText
                size="$2"
                color="$red10"
              >
                {actionError}
              </SizableText>
            ) : null}
            <XStack
              gap="$2"
              justify="flex-end"
            >
              <Dialog.Close asChild>
                <Button variant="outlined">Vazgeç</Button>
              </Dialog.Close>
              <Button
                bg="$blue10"
                disabled={action.isPending}
                onPress={() => void confirm()}
              >
                <SizableText color="#fff">
                  {action.isPending ? 'Gönderiliyor…' : 'Onayla'}
                </SizableText>
              </Button>
            </XStack>
          </Dialog.Content>
        </Dialog.Portal>
      </Dialog>
    </YStack>
  )
}
