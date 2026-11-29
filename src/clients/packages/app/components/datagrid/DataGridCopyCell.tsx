'use client'

import { Check, Copy } from '@tamagui/lucide-icons'
import { memo, useCallback, useEffect, useState } from 'react'
import { Platform } from 'react-native'
import { Button, SizableText, XStack } from '@my/ui'
import { gridLabelProps } from './a11y'

const FEEDBACK_MS = 1500

interface DataGridCopyCellProps {
  value: unknown
  /** Shown in the button label, e.g. `Customer ID`. */
  copyLabel?: string
}

export const DataGridCopyCell = memo(({ value, copyLabel = 'değer' }: DataGridCopyCellProps) => {
  const [copied, setCopied] = useState(false)
  const [failed, setFailed] = useState(false)
  const text = value != null ? String(value) : ''

  useEffect(() => {
    if (!copied && !failed) return

    const timeout = setTimeout(() => {
      setCopied(false)
      setFailed(false)
    }, FEEDBACK_MS)

    return () => clearTimeout(timeout)
  }, [copied, failed])

  const handlePress = useCallback(
    async (event: unknown) => {
      // Keep the copy button from triggering the row's onRowPress.
      ;(event as { stopPropagation?: () => void } | undefined)?.stopPropagation?.()

      try {
        await navigator.clipboard.writeText(text)
        setCopied(true)
        setFailed(false)
      } catch {
        setCopied(false)
        setFailed(true)
      }
    },
    [text]
  )

  if (!text) {
    return (
      <SizableText
        size="$3"
        color="$color11"
      >
        —
      </SizableText>
    )
  }

  return (
    <XStack
      flex={1}
      minWidth={0}
      items="center"
      gap="$1"
    >
      <SizableText
        flex={1}
        minWidth={0}
        size="$3"
        color="$color11"
        numberOfLines={1}
      >
        {text}
      </SizableText>
      {Platform.OS === 'web' ? (
        <Button
          size="$2"
          circular
          chromeless
          {...gridLabelProps(`${copyLabel} kopyala`)}
          icon={
            copied ? (
              <Check
                size={14}
                color="$green10"
              />
            ) : (
              <Copy
                size={14}
                color={failed ? '$red10' : '$color10'}
              />
            )
          }
          onPress={handlePress}
        />
      ) : null}
    </XStack>
  )
})

DataGridCopyCell.displayName = 'DataGridCopyCell'
