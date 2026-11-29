'use client'

import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Card, Input, SizableText, XStack, YStack } from '@my/ui'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useRouter } from 'solito/navigation'
import { z } from 'zod'
import { useImports } from '../../api/hooks'
import type { ImportListParams, ImportStatus } from '../../api/types'
import { ImportStatus as Status } from '../../api/types'
import { Pagination } from '../../components/Pagination'
import { ErrorView, LoadingView } from '../../components/StateViews'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime, formatNumber } from '../../lib/format'

const PAGE_SIZE = 20

const statusOptions: Array<{ label: string; value: ImportStatus | undefined }> = [
  { label: 'Tümü', value: undefined },
  { label: 'Bekliyor', value: Status.Pending },
  { label: 'İşleniyor', value: Status.Processing },
  { label: 'Tamamlandı', value: Status.Completed },
  { label: 'Kısmen tamamlandı', value: Status.PartiallyCompleted },
  { label: 'Başarısız', value: Status.Failed },
  { label: 'İptal edildi', value: Status.Cancelled },
]

const validDateOrEmpty = (value: string) =>
  value.trim() === '' || !Number.isNaN(new Date(value).getTime())

const filterSchema = z
  .object({
    search: z.string().max(200, 'Arama en fazla 200 karakter olabilir.'),
    status: z.number().nullable(),
    from: z.string().refine(validDateOrEmpty, 'Geçerli bir başlangıç tarihi girin.'),
    to: z.string().refine(validDateOrEmpty, 'Geçerli bir bitiş tarihi girin.'),
  })
  .refine(
    (values) =>
      !values.from ||
      !values.to ||
      new Date(values.from).getTime() <= new Date(values.to).getTime(),
    { message: 'Başlangıç tarihi bitiş tarihinden sonra olamaz.', path: ['from'] }
  )

type FilterForm = z.infer<typeof filterSchema>

export function HistoryScreen() {
  const router = useRouter()
  const [params, setParams] = useState<ImportListParams>({ page: 1, pageSize: PAGE_SIZE })
  const query = useImports(params)
  const { control, handleSubmit, formState } = useForm<FilterForm>({
    resolver: zodResolver(filterSchema),
    defaultValues: { search: '', status: null, from: '', to: '' },
  })

  const apply = (values: FilterForm) => {
    setParams({
      page: 1,
      pageSize: PAGE_SIZE,
      search: values.search.trim() || undefined,
      status: values.status ?? undefined,
      from: values.from ? new Date(values.from).toISOString() : undefined,
      to: values.to ? new Date(values.to).toISOString() : undefined,
    })
  }

  return (
    <YStack gap="$4">
      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
        gap="$3"
      >
        <XStack
          gap="$3"
          flexWrap="wrap"
          items="flex-end"
        >
          <YStack
            flex={1}
            minWidth={180}
            gap="$1"
          >
            <SizableText
              size="$2"
              color="$color10"
            >
              Dosya adı
            </SizableText>
            <Controller
              control={control}
              name="search"
              render={({ field }) => (
                <Input
                  placeholder="Örn. customers.csv"
                  value={field.value}
                  onChangeText={field.onChange}
                />
              )}
            />
          </YStack>
          <YStack
            gap="$1"
            minWidth={150}
          >
            <SizableText
              size="$2"
              color="$color10"
            >
              Başlangıç
            </SizableText>
            <Controller
              control={control}
              name="from"
              render={({ field }) => (
                <Input
                  value={field.value}
                  onChangeText={field.onChange}
                  placeholder="2026-01-01"
                />
              )}
            />
          </YStack>
          <YStack
            gap="$1"
            minWidth={150}
          >
            <SizableText
              size="$2"
              color="$color10"
            >
              Bitiş
            </SizableText>
            <Controller
              control={control}
              name="to"
              render={({ field }) => (
                <Input
                  value={field.value}
                  onChangeText={field.onChange}
                  placeholder="2026-12-31"
                />
              )}
            />
          </YStack>
          <Button
            bg="$blue10"
            onPress={() => void handleSubmit(apply)()}
          >
            <SizableText color="$color0">Filtrele</SizableText>
          </Button>
        </XStack>

        <Controller
          control={control}
          name="status"
          render={({ field }) => (
            <XStack
              gap="$2"
              flexWrap="wrap"
            >
              {statusOptions.map((option) => {
                const selected = field.value === option.value
                return (
                  <Button
                    key={option.label}
                    size="$3"
                    bg={selected ? '$blue10' : '$color3'}
                    onPress={() => field.onChange(option.value ?? null)}
                  >
                    <SizableText color={selected ? '$color0' : '$color12'}>
                      {option.label}
                    </SizableText>
                  </Button>
                )
              })}
            </XStack>
          )}
        />
        {formState.errors.search ? (
          <SizableText
            size="$2"
            color="$red10"
          >
            {formState.errors.search.message}
          </SizableText>
        ) : null}
        {formState.errors.from ? (
          <SizableText
            size="$2"
            color="$red10"
          >
            {formState.errors.from.message}
          </SizableText>
        ) : null}
        {formState.errors.to ? (
          <SizableText
            size="$2"
            color="$red10"
          >
            {formState.errors.to.message}
          </SizableText>
        ) : null}
      </Card>

      {query.isPending ? <LoadingView /> : null}
      {query.isError ? (
        <ErrorView
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      ) : null}
      {query.data?.items.length === 0 ? (
        <SizableText color="$color10">Filtreye uyan import işlemi bulunamadı.</SizableText>
      ) : null}

      {query.data?.items.map((job) => (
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
              minWidth={200}
              gap="$1"
            >
              <SizableText fontWeight="600">{job.fileName}</SizableText>
              <SizableText
                size="$2"
                color="$color10"
              >
                {job.id}
              </SizableText>
              <SizableText
                size="$2"
                color="$color10"
              >
                {formatDateTime(job.createdAt)}
              </SizableText>
            </YStack>
            <StatusBadge status={job.status} />
          </XStack>
          <XStack
            gap="$4"
            flexWrap="wrap"
            pt="$2"
          >
            <SizableText size="$2">Toplam: {formatNumber(job.totalRecords)}</SizableText>
            <SizableText size="$2">Başarılı: {formatNumber(job.successfulRecords)}</SizableText>
            <SizableText size="$2">Hatalı: {formatNumber(job.failedRecords)}</SizableText>
            <SizableText size="$2">Duplicate: {formatNumber(job.duplicateRecords)}</SizableText>
          </XStack>
        </Card>
      ))}

      {query.data ? (
        <Pagination
          page={query.data.page}
          pageSize={query.data.pageSize}
          totalCount={query.data.totalCount}
          onChange={(page) => setParams((current) => ({ ...current, page }))}
        />
      ) : null}
    </YStack>
  )
}
