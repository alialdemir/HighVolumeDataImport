'use client'

import { memo } from 'react'
import { SizableText } from 'tamagui'

interface DataGridDateCellProps {
  value: unknown
}

/** API timestamps are ISO strings; the grid shows the day only. */
export const DataGridDateCell = memo(({ value }: DataGridDateCellProps) => {
  const day = typeof value === 'string' && value ? value.slice(0, 10) : ''

  return (
    <SizableText
      flex={1}
      minWidth={0}
      size="$3"
      color="$color11"
      numberOfLines={1}
    >
      {day || '—'}
    </SizableText>
  )
})

DataGridDateCell.displayName = 'DataGridDateCell'
