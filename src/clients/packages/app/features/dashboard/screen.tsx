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

  if (statsQuery.isPending) return <LoadingView label="İstatistikler alınıyor…" />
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
        <Button onPress={() => router.push('/imports/upload')}>Yeni CSV yükle</Button>
        <Button
          variant="outlined"
          onPress={() => router.push('/imports')}
        >
          Tüm işlemler
        </Button>
      </XStack>

      <XStack
        gap={isMobile ? '$2' : '$3'}
        flexWrap="wrap"
      >
        <MetricCard
          compact={isMobile}
          label="Toplam import"
          value={formatNumber(stats.totalImports)}
        />
        <MetricCard
          compact={isMobile}
          label="Tamamlanan"
          value={formatNumber(stats.completedImports)}
          color="$green10"
        />
        <MetricCard
          compact={isMobile}
          label="Devam eden"
          value={formatNumber(stats.activeImports)}
          color="$blue10"
        />
        <MetricCard
          compact={isMobile}
          label="Başarısız"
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
          label="Toplam kayıt"
          value={formatNumber(stats.totalRecords)}
        />
        <MetricCard
          compact={isMobile}
          label="İşlenen kayıt"
          value={formatNumber(stats.processedRecords)}
        />
        <MetricCard
          compact={isMobile}
          label="Başarılı kayıt"
          value={formatNumber(stats.successfulRecords)}
          color="$green10"
        />
        <MetricCard
          compact={isMobile}
          label="Hatalı kayıt"
          value={formatNumber(stats.failedRecords)}
          color="$red10"
        />
        <MetricCard
          compact={isMobile}
          label="Duplicate kayıt"
          value={formatNumber(stats.duplicateRecords)}
          color="$orange10"
        />
      </XStack>

      <YStack gap="$3">
        <H3 size="$5">Son import işlemleri</H3>
        {importsQuery.isPending ? <LoadingView /> : null}
        {importsQuery.isError ? (
          <ErrorView
            error={importsQuery.error}
            onRetry={() => void importsQuery.refetch()}
          />
        ) : null}
        {importsQuery.data?.items.length === 0 ? (
          <Paragraph color="$color10">Henüz bir import işlemi yok.</Paragraph>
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
                {formatNumber(job.successfulRecords)} / {formatNumber(job.totalRecords)} kayıt
              </SizableText>
            </XStack>
          </Card>
        ))}
      </YStack>
    </YStack>
  )
}
