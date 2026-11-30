'use client'

import { memo } from 'react'
import { SizableText, YStack } from 'tamagui'

/** Values an API may use for "true": a real boolean, a flag number, or a status string. */
const TRUTHY_TEXTS = new Set(['true', 'active', 'yes', 'enabled', '1'])

export const toBooleanValue = (value: unknown): boolean => {
  if (typeof value === 'boolean') return value
  if (typeof value === 'number') return value !== 0
  if (typeof value === 'string') return TRUTHY_TEXTS.has(value.trim().toLowerCase())

  return false
}

interface DataGridBooleanCellProps {
  value: unknown
  trueText?: string
  falseText?: string
}

export const DataGridBooleanCell = memo(
  ({ value, trueText = 'Active', falseText = 'Inactive' }: DataGridBooleanCellProps) => {
    const isTrue = toBooleanValue(value)

    return (
      <YStack
        px="$2"
        py="$1"
        bg={isTrue ? '$green2' : '$color2'}
        borderRadius={4}
        self="center"
      >
        <SizableText
          size="$2"
          color={isTrue ? '$green11' : '$color11'}
        >
          {isTrue ? trueText : falseText}
        </SizableText>
      </YStack>
    )
  }
)

DataGridBooleanCell.displayName = 'DataGridBooleanCell'
