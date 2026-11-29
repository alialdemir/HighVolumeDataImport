'use client'

import { Button, Dialog, SizableText, XStack, YStack } from '@my/ui'
import { Eye, X } from '@tamagui/lucide-icons'
import { useEffect, useState } from 'react'
import type { Customer } from '../../api/types'
import { useCustomer, useCustomers } from '../../api/hooks'
import { DataGrid, type DataGridColumn } from '../../components/datagrid'
import { ErrorView } from '../../components/StateViews'
import { formatDateTime, maskNationalId } from '../../lib/format'

const PAGE_SIZE = 20
const SEARCH_MAX_LENGTH = 200
const SEARCH_DEBOUNCE_MS = 400

export function CustomersScreen({ initialSearch = '' }: { initialSearch?: string }) {
  const [searchInput, setSearchInput] = useState(initialSearch)
  const [search, setSearch] = useState(initialSearch)
  const [searchError, setSearchError] = useState<string | null>(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(PAGE_SIZE)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const query = useCustomers({ page, pageSize, search: search || undefined })
  const detail = useCustomer(selectedId ?? '', Boolean(selectedId))

  useEffect(() => {
    const term = searchInput.trim()

    if (term.length > SEARCH_MAX_LENGTH) {
      setSearchError(`Arama en fazla ${SEARCH_MAX_LENGTH} karakter olabilir.`)
      return
    }

    setSearchError(null)
    if (term === search) return

    const timeout = setTimeout(() => {
      setSearch(term)
      setPage(1)
      setSelectedId(null)
    }, SEARCH_DEBOUNCE_MS)

    return () => clearTimeout(timeout)
  }, [searchInput, search])

  const columns: DataGridColumn[] = [
    {
      key: 'fullName',
      label: 'Ad Soyad',
      width: 220,
      render: (_value, row) => (
        <SizableText
          flex={1}
          minW={0}
          size="$3"
          fontWeight="700"
          color="$color12"
          numberOfLines={1}
        >
          {row.firstName} {row.lastName}
        </SizableText>
      ),
    },
    {
      key: 'customerId',
      label: 'Customer ID',
      width: 160,
      type: 'copy',
      copyLabel: 'Customer ID',
    },
    {
      key: 'email',
      label: 'E-posta',
      width: 220,
      type: 'copy',
      copyLabel: 'E-posta',
    },
    {
      key: 'phone',
      label: 'Telefon',
      width: 140,
    },
    {
      key: 'nationalId',
      label: 'T.C. Kimlik',
      width: 150,
      render: (_value, row) => (
        <SizableText
          flex={1}
          minW={0}
          size="$3"
          color="$color11"
          numberOfLines={1}
        >
          {maskNationalId(row.nationalId)}
        </SizableText>
      ),
    },
    {
      key: 'birthDate',
      label: 'Doğum tarihi',
      width: 120,
      type: 'date',
    },
    {
      key: 'importedAt',
      label: 'İçe aktarma',
      width: 170,
      render: (_value, row) => (
        <SizableText
          flex={1}
          minW={0}
          size="$2"
          color="$color11"
          numberOfLines={1}
        >
          {formatDateTime(row.importedAt)}
        </SizableText>
      ),
    },
    {
      key: 'actions',
      label: 'İşlemler',
      width: 70,
      type: 'actions',
      actions: [
        {
          text: 'Detay',
          icon: Eye,
          onPress: (row) => setSelectedId(row.customerId),
        },
      ],
    },
  ]

  return (
    <YStack gap="$4">
      <Dialog
        open={Boolean(selectedId)}
        onOpenChange={(open) => {
          if (!open) setSelectedId(null)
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
            <XStack
              items="center"
              justify="space-between"
              gap="$3"
            >
              <Dialog.Title>Müşteri detayı</Dialog.Title>
              <Dialog.Close asChild>
                <Button
                  size="$3"
                  circular
                  chromeless
                  aria-label="Detayı kapat"
                  icon={
                    <X
                      size={18}
                      color="$color11"
                    />
                  }
                />
              </Dialog.Close>
            </XStack>

            <Dialog.Description>
              {selectedId ? `Customer ID: ${selectedId}` : null}
            </Dialog.Description>

            <YStack
              borderTopWidth={1}
              borderColor="$borderColor"
              pt="$3"
              gap="$2"
            >
              {detail.isPending ? <SizableText size="$2">Yükleniyor…</SizableText> : null}
              {detail.isError ? <ErrorView error={detail.error} /> : null}
              {detail.data ? (
                <YStack gap="$1">
                  <SizableText fontWeight="700">
                    {detail.data.firstName} {detail.data.lastName}
                  </SizableText>
                  <SizableText size="$2">Customer ID: {detail.data.customerId}</SizableText>
                  <SizableText size="$2">E-posta: {detail.data.email}</SizableText>
                  <SizableText size="$2">Telefon: {detail.data.phone ?? '—'}</SizableText>
                  <SizableText size="$2">
                    T.C. Kimlik: {maskNationalId(detail.data.nationalId)}
                  </SizableText>
                  <SizableText size="$2">Doğum tarihi: {detail.data.birthDate ?? '—'}</SizableText>
                  <SizableText size="$2">
                    Kayıt: {formatDateTime(detail.data.createdDate)}
                  </SizableText>
                </YStack>
              ) : null}
            </YStack>

            <XStack justify="flex-end">
              <Dialog.Close asChild>
                <Button variant="outlined">Kapat</Button>
              </Dialog.Close>
            </XStack>
          </Dialog.Content>
        </Dialog.Portal>
      </Dialog>

      {searchError ? (
        <SizableText
          size="$2"
          color="$red10"
        >
          {searchError}
        </SizableText>
      ) : null}

      {query.isError ? (
        <ErrorView
          error={query.error}
          onRetry={() => void query.refetch()}
        />
      ) : null}

      <DataGrid
        rows={query.data?.items ?? []}
        columns={columns}
        page={page}
        pageSize={pageSize}
        totalCount={query.data?.totalCount ?? 0}
        onPageChange={setPage}
        onPageSizeChange={(size) => {
          setPageSize(size)
          setPage(1)
        }}
        search={searchInput}
        onSearchChange={setSearchInput}
        searchPlaceholder="Ad, soyad, Customer ID veya e-posta"
        isLoading={query.isPending}
        isFetching={query.isFetching}
        onRefresh={() => void query.refetch()}
        onRowPress={(row) => setSelectedId((row as Customer).customerId)}
        getRowKey={(row) => (row as Customer).id}
        title="Müşteriler"
        description={
          query.data
            ? `${query.data.totalCount} müşteri listeleniyor. Satıra tıklayarak detayı görebilirsiniz.`
            : undefined
        }
        emptyLabel="Aramaya uygun müşteri bulunamadı."
      />
    </YStack>
  )
}
