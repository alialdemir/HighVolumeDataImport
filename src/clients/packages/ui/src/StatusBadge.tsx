import type { ComponentProps } from 'react'
import { SizableText, XStack } from 'tamagui'

/**
 * Presentation-only badge. The host app owns the domain status and decides which label/color to
 * show, so the UI package does not need to know about API types.
 */
export function StatusBadge({
  label,
  color = '$color8',
}: {
  label: string
  color?: NonNullable<ComponentProps<typeof SizableText>['color']>
}) {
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
        {label}
      </SizableText>
    </XStack>
  )
}
