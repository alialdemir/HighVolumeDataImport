'use client'

import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Card, Input, Separator, SizableText, XStack, YStack } from '@my/ui'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { useCustomer, useCustomers } from '../../api/hooks'
import { Pagination } from '../../components/Pagination'
import { ErrorView, LoadingView } from '../../components/StateViews'
import { formatDateTime, maskNationalId } from '../../lib/format'

const PAGE_SIZE = 20

const searchSchema = z.object({
  search: z.string().max(200, 'Arama en fazla 200 karakter olabilir.'),
})

type SearchForm = z.infer<typeof searchSchema>

export function CustomersScreen({ initialSearch = '' }: { initialSearch?: string }) {
  const [search, setSearch] = useState(initialSearch)
  const [page, setPage] = useState(1)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const query = useCustomers({ page, pageSize: PAGE_SIZE, search: search || undefined })
  const detail = useCustomer(selectedId ?? '', Boolean(selectedId))
  const { control, handleSubmit, formState } = useForm<SearchForm>({
    resolver: zodResolver(searchSchema),
    defaultValues: { search: initialSearch },
  })

  return (
    <YStack gap="$4">
      <Card
        borderWidth={1}
        borderColor="$borderColor"
        p="$4"
      >
        <XStack
          gap="$3"
          flexWrap="wrap"
          items="flex-end"
        >
          <YStack
            flex={1}
            minWidth={220}
            gap="$1"
          >
            <SizableText
              size="$2"
              color="$color10"
            >
              Ad, soyad, Customer ID veya e-posta
            </SizableText>
            <Controller
              control={control}
              name="search"
              render={({ field }) => (
                <Input
                  placeholder="Örn. Ayşe veya CUST-1"
                  value={field.value}
                  onChangeText={field.onChange}
                />
              )}
            />
          </YStack>
          <Button
            bg="$blue10"
            onPress={() =>
              void handleSubmit((values) => {
                setSearch(values.search.trim())
                setPage(1)
                setSelectedId(null)
              })()
            }
          >
            <SizableText color="$color0">Ara</SizableText>
          </Button>
        </XStack>
        {formState.errors.search ? (
          <SizableText
            size="$2"
            color="$red10"
            pt="$2"
          >
            {formState.errors.search.message}
          </SizableText>
        ) : null}
      </Card>

      {selectedId ? (
        <Card
          borderWidth={1}
          borderColor="$borderColor"
          p="$4"
          gap="$2"
        >
          <XStack
            items="center"
            justify="space-between"
            gap="$2"
          >
            <SizableText fontWeight="700">Müşteri detayı</SizableText>
            <Button
              size="$3"
              variant="outlined"
              onPress={() => setSelectedId(null)}
            >
              Kapat
            </Button>
          </XStack>
          <Separator />
          {detail.isPending ? <LoadingView /> : null}
          {detail.isError ? <ErrorView error={detail.error} /> : null}
          {detail.data ? (
            <YStack gap="$1">
              <SizableText>
                {detail.data.firstName} {detail.data.lastName}
              </SizableText>
              <SizableText size="$2">Customer ID: {detail.data.customerId}</SizableText>
              <SizableText size="$2">E-posta: {detail.data.email}</SizableText>
              <SizableText size="$2">Telefon: {detail.data.phone ?? '—'}</SizableText>
              <SizableText size="$2">
                T.C. Kimlik: {maskNationalId(detail.data.nationalId)}
              </SizableText>
              <SizableText size="$2">Doğum tarihi: {detail.data.birthDate ?? '—'}</SizableText>
              <SizableText size="$2">Kayıt: {formatDateTime(detail.data.createdDate)}</SizableText>
            </YStack>
          ) : null}
        </Card>
      ) : null}

      {query.isPending ? <LoadingView /> : null}
      {query.isError ? (
        <ErrorView
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      ) : null}
      {query.data?.items.length === 0 ? (
        <SizableText color="$color10">Aramaya uygun müşteri bulunamadı.</SizableText>
      ) : null}

      {query.data?.items.map((customer) => (
        <Card
          key={customer.id}
          borderWidth={1}
          borderColor="$borderColor"
          p="$3"
          cursor="pointer"
          onPress={() => setSelectedId(customer.customerId)}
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
              <SizableText fontWeight="600">
                {customer.firstName} {customer.lastName}
              </SizableText>
              <SizableText
                size="$2"
                color="$color10"
              >
                {customer.customerId}
              </SizableText>
              <SizableText
                size="$2"
                color="$color10"
              >
                {customer.email}
              </SizableText>
            </YStack>
            <SizableText
              size="$2"
              color="$color10"
            >
              {formatDateTime(customer.importedAt)}
            </SizableText>
          </XStack>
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
