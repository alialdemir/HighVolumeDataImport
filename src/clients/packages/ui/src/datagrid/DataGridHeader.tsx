'use client'

import { ArrowDown, ArrowUp, ArrowUpDown } from '@tamagui/lucide-icons'
import { memo } from 'react'
import { Button, SizableText, XStack } from 'tamagui'
import { getColumnMinWidth, getColumnWidth } from './columnLayout'
import type { DataGridColumn, SortOrder } from './types'

const ROW_HEIGHT = 36

interface DataGridHeaderProps<TKey extends string> {
  columns: DataGridColumn<TKey>[]
  sortField?: string
  sortOrder: SortOrder
  onSort?: (field: string) => void
  /** Fill the available width; when false columns keep their declared width and the grid scrolls. */
  fluid?: boolean
}

export const DataGridHeader = memo(function DataGridHeader<TKey extends string>({
  columns,
  sortField,
  sortOrder,
  onSort,
  fluid = true,
}: DataGridHeaderProps<TKey>) {
  return (
    <XStack
      borderBottomWidth={1}
      borderColor="$borderColor"
      height={ROW_HEIGHT}
      bg="$color2"
    >
      {columns.map((column) => {
        const width = getColumnWidth(column)
        const sortable = Boolean(onSort && column.sortable && column.type !== 'actions')
        const isSorted = sortable && sortField === String(column.key)

        return (
          <Button
            key={String(column.key)}
            flexGrow={fluid ? width : 0}
            flexBasis={fluid ? 0 : width}
            flexShrink={fluid ? 1 : 0}
            minWidth={getColumnMinWidth(column, fluid)}
            height={ROW_HEIGHT}
            size="$1"
            onPress={() => sortable && onSort?.(String(column.key))}
            disabled={!sortable}
            justify="flex-start"
            bg="transparent"
          >
            <XStack
              flex={1}
              minWidth={0}
              gap="$1"
              items="center"
            >
              <SizableText
                flex={1}
                minWidth={0}
                numberOfLines={1}
                size="$2"
                fontWeight="700"
                color="$color12"
              >
                {column.label}
              </SizableText>
              {sortable ? (
                isSorted && sortOrder === 'asc' ? (
                  <ArrowUp
                    size={14}
                    color="$green10"
                  />
                ) : isSorted && sortOrder === 'desc' ? (
                  <ArrowDown
                    size={14}
                    color="$green10"
                  />
                ) : (
                  <ArrowUpDown
                    size={14}
                    color="$color10"
                  />
                )
              ) : null}
            </XStack>
          </Button>
        )
      })}
    </XStack>
  )
})
