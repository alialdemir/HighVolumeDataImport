import { SizableText, XStack } from '@my/ui'
import type { ImportStatus } from '../api/types'
import { statusColor, statusLabel } from '../lib/format'

export function StatusBadge({ status }: { status: ImportStatus }) {
  const color = statusColor(status)
  return (
    <XStack
      px="$2"
      py="$1"
      borderRadius="$10"
      borderWidth={1}
      borderColor={color}
      bg="$color2"
    >
      <SizableText
        size="$2"
        color={color}
        fontWeight="600"
      >
        {statusLabel(status)}
      </SizableText>
    </XStack>
  )
}
