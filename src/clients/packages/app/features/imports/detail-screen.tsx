'use client'

import {
  Button,
  Card,
  Dialog,
  ErrorView,
  LoadingView,
  Paragraph,
  Progress,
  Separator,
  SizableText,
  StatusBadge,
  XStack,
  YStack,
} from '@my/ui'
import { useState } from 'react'
import type { ReactNode } from 'react'
import { useAppRouter } from 'app/navigation/use-app-router'
import { useCancelImport, useImport, useImportSummary, useRetryImport } from '../../api/hooks'
import { isActiveImportStatus } from '../../api/types'
import {
  errorMessage,
  formatBytes,
  formatDateTime,
  formatDuration,
  formatNumber,
  formatRate,
  statusColor,
  statusLabel,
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

  if (importQuery.isPending) return <LoadingView label="Loading import details…" />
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
  const actionLabel = pendingAction === 'retry' ? 'Retry' : 'Cancel'

  const openAction = (next: 'retry' | 'cancel') => {
    setActionError(null)
    setActionSuccess(null)
    setPendingAction(next)
  }

  const confirm = async () => {
    setActionError(null)
    try {
      await action.mutateAsync(id)
      setActionSuccess(pendingAction === 'retry' ? 'Retry queued.' : 'Cancellation request sent.')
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
          Back
        </Button>
        <Button
          variant="outlined"
          onPress={() => router.push(`/imports/${id}/errors`)}
        >
          Error report
        </Button>
        {active ? (
          <Button
            bg="$blue10"
            disabled={cancel.isPending}
            onPress={() => openAction('cancel')}
          >
            <SizableText color="#fff">Cancel import</SizableText>
          </Button>
        ) : (
          <Button
            bg="$blue10"
            disabled={retry.isPending}
            onPress={() => openAction('retry')}
          >
            <SizableText color="#fff">Retry</SizableText>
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
          <StatusBadge
            label={statusLabel(job.status)}
            color={statusColor(job.status)}
          />
        </XStack>
        <Separator />
        <InfoRow
          label="File size"
          value={formatBytes(job.fileSize)}
        />
        <InfoRow
          label="Created"
          value={formatDateTime(job.createdAt)}
        />
        <InfoRow
          label="Started"
          value={formatDateTime(job.startedAt)}
        />
        <InfoRow
          label="Completed"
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
          <SizableText fontWeight="700">Progress</SizableText>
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
          <SizableText size="$2">Total: {formatNumber(job.totalRecords)}</SizableText>
          <SizableText size="$2">Processed: {formatNumber(job.processedRecords)}</SizableText>
          <SizableText size="$2">Batch: {formatNumber(job.currentBatch)}</SizableText>
        </XStack>
        <Separator />
        <InfoRow
          label="Duration"
          value={formatDuration(summary?.durationSeconds)}
        />
        <InfoRow
          label="Rate"
          value={formatRate(summary?.recordsPerSecond)}
        />
        <InfoRow
          label="Successful"
          value={formatNumber(job.successfulRecords)}
        />
        <InfoRow
          label="Failed"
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
            <Dialog.Title>{actionLabel} confirmation</Dialog.Title>
            <Dialog.Description>
              This action will be sent to the real backend API for import {id}.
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
                <Button variant="outlined">Cancel</Button>
              </Dialog.Close>
              <Button
                bg="$blue10"
                disabled={action.isPending}
                onPress={() => void confirm()}
              >
                <SizableText color="#fff">
                  {action.isPending ? 'Submitting…' : 'Confirm'}
                </SizableText>
              </Button>
            </XStack>
          </Dialog.Content>
        </Dialog.Portal>
      </Dialog>
    </YStack>
  )
}
