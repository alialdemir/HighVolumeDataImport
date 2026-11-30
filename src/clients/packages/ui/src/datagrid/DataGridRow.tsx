'use client'

import { memo } from 'react'
import { SizableText, XStack } from 'tamagui'
import { DataGridActionsCell } from './DataGridActionsCell'
import { DataGridBooleanCell } from './DataGridBooleanCell'
import { DataGridCopyCell } from './DataGridCopyCell'
import { DataGridDateCell } from './DataGridDateCell'
import { getColumnMinWidth, getColumnWidth } from './columnLayout'
import type { DataGridColumn } from './types'

const ROW_HEIGHT = 44

interface DataGridRowProps<TData, TKey extends string> {
  row: TData
  columns: DataGridColumn<TKey>[]
  index: number
  /** Fill the available width; when false columns keep their declared width and the grid scrolls. */
  fluid?: boolean
}

export const DataGridRow = memo(function DataGridRow<TData, TKey extends string>({
  row,
  columns,
  index,
  fluid = true,
}: DataGridRowProps<TData, TKey>) {
  const isEven = index % 2 === 0

  return (
    <XStack
      borderBottomWidth={1}
      borderColor="$borderColor"
      bg={isEven ? '$color1' : '$color2'}
      hoverStyle={{ bg: '$color2' }}
      height={ROW_HEIGHT}
      items="center"
      px="$2"
    >
      {columns.map((column) => {
        const value = (row as unknown as Record<string, unknown>)?.[String(column.key)]
        const width = getColumnWidth(column)

        return (
          <XStack
            key={String(column.key)}
            flexGrow={fluid ? width : 0}
            flexBasis={fluid ? 0 : width}
            flexShrink={fluid ? 1 : 0}
            minWidth={getColumnMinWidth(column, fluid)}
            height={ROW_HEIGHT}
            items="center"
            justify={column.type === 'actions' ? 'flex-end' : 'unset'}
            px="$1"
          >
            {column.type === 'actions' ? (
              <DataGridActionsCell
                row={row}
                actions={column.actions ?? []}
              />
            ) : column.render ? (
              column.render(value, row)
            ) : column.type === 'boolean' ? (
              <DataGridBooleanCell
                value={value}
                trueText={column.trueText}
                falseText={column.falseText}
              />
            ) : column.type === 'copy' ? (
              <DataGridCopyCell
                value={value}
                copyLabel={column.copyLabel ?? column.label}
              />
            ) : column.type === 'date' ? (
              <DataGridDateCell value={value} />
            ) : (
              <SizableText
                flex={1}
                minWidth={0}
                size="$3"
                color="$color11"
                numberOfLines={1}
              >
                {value != null ? String(value) : '—'}
              </SizableText>
            )}
          </XStack>
        )
      })}
    </XStack>
  )
})
