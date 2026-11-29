'use client'

import { Button, Card, H3, Paragraph, Separator, SizableText, XStack, YStack } from '@my/ui'
import { useAppRouter } from 'app/navigation/use-app-router'
import { useImportStats, useImports } from '../../api/hooks'
import { ErrorView, LoadingView } from '../../components/StateViews'
import { MetricCard } from '../../components/MetricCard'
import { StatusBadge } from '../../components/StatusBadge'
import { useIsMobile } from '../../components/datagrid/useIsMobile'
import { formatDateTime, formatNumber } from '../../lib/format'

export function DashboardScreen() {
  const router = useAppRouter()
  const isMobile = useIsMobile()
  const statsQuery = useImportStats()
  const importsQuery = useImports({ page: 1, pageSize: 5 })

  if (statsQuery.isPending) return <LoadingView label="Loading statistics…" />
  if (statsQuery.isError) {
    return (
      <ErrorView
        error={statsQuery.error}
        onRetry={() => void statsQuery.refetch()}
      />
    )
  }

  const stats = statsQuery.data
  const successRate =
    stats.processedRecords > 0
      ? Math.round((stats.successfulRecords / stats.processedRecords) * 100)
      : 0

  return (
    <YStack gap="$5">
      <XStack
        gap="$2"
        flexWrap="wrap"
      >
        <Button onPress={() => router.push('/imports/upload')}>Upload new CSV</Button>
        <Button
          variant="outlined"
          onPress={() => router.push('/imports')}
        >
          All imports
        </Button>
      </XStack>

      <XStack
        gap={isMobile ? '$2' : '$3'}
        flexWrap="wrap"
      >
        <MetricCard
          compact={isMobile}
          label="Total imports"
          value={formatNumber(stats.totalImports)}
        />
        <MetricCard
          compact={isMobile}
          label="Completed"
          value={formatNumber(stats.completedImports)}
          color="$green10"
        />
        <MetricCard
          compact={isMobile}
          label="In progress"
          value={formatNumber(stats.activeImports)}
          color="$blue10"
        />
        <MetricCard
          compact={isMobile}
          label="Failed"
          value={formatNumber(stats.failedImports)}
          color="$red10"
        />
      </XStack>

      <XStack
        gap={isMobile ? '$2' : '$3'}
        flexWrap="wrap"
      >
        <MetricCard
          compact={isMobile}
          label="Total records"
          value={formatNumber(stats.totalRecords)}
        />
        <MetricCard
          compact={isMobile}
          label="Processed records"
          value={formatNumber(stats.processedRecords)}
        />
        <MetricCard
          compact={isMobile}
          label="Successful records"
          value={formatNumber(stats.successfulRecords)}
          color="$green10"
        />
        <MetricCard
          compact={isMobile}
          label="Failed records"
          value={formatNumber(stats.failedRecords)}
          color="$red10"
        />
        <MetricCard
          compact={isMobile}
          label="Duplicate records"
          value={formatNumber(stats.duplicateRecords)}
          color="$orange10"
        />
      </XStack>

      <YStack gap="$3">
        <H3 size="$5">Recent imports</H3>
        {importsQuery.isPending ? <LoadingView /> : null}
        {importsQuery.isError ? (
          <ErrorView
            error={importsQuery.error}
            onRetry={() => void importsQuery.refetch()}
          />
        ) : null}
        {importsQuery.data?.items.length === 0 ? (
          <Paragraph color="$color10">No imports yet.</Paragraph>
        ) : null}
        {importsQuery.data?.items.map((job) => (
          <Card
            key={job.id}
            borderWidth={1}
            borderColor="$borderColor"
            p="$3"
            cursor="pointer"
            onPress={() => router.push(`/imports/${job.id}`)}
          >
            <XStack
              items="center"
              justify="space-between"
              gap="$3"
              flexWrap="wrap"
            >
              <YStack
                flex={1}
                minWidth={180}
                gap="$1"
              >
                <SizableText fontWeight="600">{job.fileName}</SizableText>
                <SizableText
                  size="$2"
                  color="$color10"
                >
                  {formatDateTime(job.createdAt)}
                </SizableText>
              </YStack>
              <StatusBadge status={job.status} />
              <SizableText
                size="$2"
                color="$color10"
              >
                {formatNumber(job.successfulRecords)} / {formatNumber(job.totalRecords)} records
              </SizableText>
            </XStack>
          </Card>
        ))}
      </YStack>
    </YStack>
  )
}
