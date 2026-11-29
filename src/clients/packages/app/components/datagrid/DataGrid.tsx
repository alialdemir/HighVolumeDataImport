'use client'

import { RotateCw } from '@tamagui/lucide-icons'
import { memo, useCallback, useMemo, useState } from 'react'
import { Button, ScrollView, SizableText, XStack, YStack } from '@my/ui'
import { DataGridHeader } from './DataGridHeader'
import { DataGridPagination } from './DataGridPagination'
import { DataGridRow } from './DataGridRow'
import { DataGridSearch } from './DataGridSearch'
import { gridLabelProps } from './a11y'
import { getTableMinWidth } from './columnLayout'
import type { DataGridColumn, SortOrder } from './types'
import { useIsMobile } from './useIsMobile'

export interface DataGridProps<TData, TKey extends string = string> {
  rows: TData[]
  columns: DataGridColumn<TKey>[]
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
  onPageSizeChange: (pageSize: number) => void
  search?: string
  onSearchChange?: (value: string) => void
  searchPlaceholder?: string
  sortField?: string
  sortOrder?: SortOrder
  onSort?: (field: string) => void
  isLoading?: boolean
  isFetching?: boolean
  onRefresh?: () => void
  onRowPress?: (row: TData) => void
  getRowKey?: (row: TData, index: number) => string | number
  title?: string
  description?: string
  emptyLabel?: string
}

/**
 * Controlled, responsive Tamagui data grid. The screen owns fetching, search and pagination so
 * every row comes from the real API; the grid only renders and lays them out.
 */
export const DataGrid = memo(function DataGrid<TData, TKey extends string = string>({
  rows,
  columns,
  page,
  pageSize,
  totalCount,
  onPageChange,
  onPageSizeChange,
  search,
  onSearchChange,
  searchPlaceholder,
  sortField,
  sortOrder = 'asc',
  onSort,
  isLoading = false,
  isFetching = false,
  onRefresh,
  onRowPress,
  getRowKey,
  title,
  description,
  emptyLabel = 'Kayıt bulunamadı.',
}: DataGridProps<TData, TKey>) {
  const isMobile = useIsMobile()
  const [isHovered, setIsHovered] = useState(false)

  const handleRowPress = useCallback((row: TData) => onRowPress?.(row), [onRowPress])

  // On desktop columns share the available width; on mobile they keep their declared width and
  // the grid scrolls horizontally instead of squeezing every cell.
  const fluidColumns = !isMobile
  const minTableWidth = useMemo(
    () => getTableMinWidth(columns, fluidColumns),
    [columns, fluidColumns]
  )
  const totalPages = Math.ceil(totalCount / pageSize)

  return (
    <YStack
      width="100%"
      minWidth={0}
      borderWidth={1}
      borderColor="$borderColor"
      borderRadius="$4"
      bg="$color1"
      overflow="hidden"
    >
      <YStack
        px="$4"
        py="$3"
        gap="$2"
      >
        {title ? (
          <SizableText
            size="$5"
            fontWeight="800"
            color="$color12"
          >
            {title}
          </SizableText>
        ) : null}
        {description ? (
          <SizableText
            size="$2"
            color="$color10"
          >
            {description}
          </SizableText>
        ) : null}

        {onSearchChange || onRefresh ? (
          <XStack
            items="center"
            justify="flex-end"
            gap="$2"
            flexWrap="wrap"
          >
            {onSearchChange ? (
              <DataGridSearch
                value={search ?? ''}
                onChange={onSearchChange}
                placeholder={searchPlaceholder}
              />
            ) : null}
            {onRefresh ? (
              <Button
                size="$4"
                variant="outlined"
                borderWidth={1}
                borderColor="$borderColor"
                {...gridLabelProps('Listeyi yenile')}
                icon={
                  <RotateCw
                    size={14}
                    color="$color11"
                  />
                }
                onPress={onRefresh}
                disabled={isFetching}
              />
            ) : null}
          </XStack>
        ) : null}
      </YStack>

      <YStack
        minHeight={200}
        position="relative"
        onMouseEnter={() => setIsHovered(true)}
        onMouseLeave={() => setIsHovered(false)}
      >
        <ScrollView
          horizontal
          showsHorizontalScrollIndicator={isHovered}
          contentContainerStyle={{ width: '100%', minWidth: minTableWidth }}
        >
          <YStack
            width="100%"
            minWidth={minTableWidth}
          >
            <DataGridHeader
              columns={columns}
              sortField={sortField}
              sortOrder={sortOrder}
              onSort={onSort}
              fluid={fluidColumns}
            />

            {isLoading && rows.length === 0 ? (
              <YStack
                minHeight={160}
                items="center"
                justify="center"
              >
                <SizableText color="$color10">Yükleniyor…</SizableText>
              </YStack>
            ) : rows.length === 0 ? (
              <YStack
                minHeight={160}
                items="center"
                justify="center"
              >
                <SizableText color="$color10">{emptyLabel}</SizableText>
              </YStack>
            ) : (
              <YStack>
                {rows.map((row, index) => (
                  <YStack
                    key={getRowKey ? getRowKey(row, index) : index}
                    onPress={() => handleRowPress(row)}
                    cursor={onRowPress ? 'pointer' : 'default'}
                  >
                    <DataGridRow
                      row={row}
                      columns={columns}
                      index={index}
                      fluid={fluidColumns}
                    />
                  </YStack>
                ))}
              </YStack>
            )}
          </YStack>
        </ScrollView>

        {isFetching && rows.length > 0 ? (
          <YStack
            position="absolute"
            top={0}
            left={0}
            right={0}
            bottom={0}
            items="center"
            justify="center"
            bg="$color1"
            opacity={0.6}
            pointerEvents="none"
          >
            <SizableText color="$color10">Yenileniyor…</SizableText>
          </YStack>
        ) : null}
      </YStack>

      <DataGridPagination
        page={page}
        totalPages={totalPages}
        totalCount={totalCount}
        pageSize={pageSize}
        onPageChange={onPageChange}
        onPageSizeChange={onPageSizeChange}
      />
    </YStack>
  )
})
