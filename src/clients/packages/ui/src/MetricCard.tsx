import { Card, H3, Paragraph, YStack } from 'tamagui'
import type { ComponentProps, ReactNode } from 'react'

export function MetricCard({
  label,
  value,
  hint,
  color = '$color12',
  compact = false,
}: {
  label: string
  value: ReactNode
  hint?: string
  color?: NonNullable<ComponentProps<typeof H3>['color']>
  compact?: boolean
}) {
  return (
    <Card
      elevation={1}
      p={compact ? '$2' : '$4'}
      flex={compact ? undefined : 1}
      width={compact ? '45%' : undefined}
      minWidth={compact ? 0 : 168}
      borderWidth={1}
      borderColor="$borderColor"
    >
      <YStack gap={compact ? '$1' : '$2'}>
        <Paragraph
          size={compact ? '$1' : '$2'}
          color="$color10"
        >
          {label}
        </Paragraph>
        <H3
          size={compact ? '$5' : '$7'}
          color={color}
        >
          {value}
        </H3>
        {hint ? (
          <Paragraph
            size="$1"
            color="$color9"
          >
            {hint}
          </Paragraph>
        ) : null}
      </YStack>
    </Card>
  )
}
