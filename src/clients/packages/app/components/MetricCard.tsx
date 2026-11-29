import { Card, H3, Paragraph, YStack } from '@my/ui'
import type { ComponentProps, ReactNode } from 'react'

export function MetricCard({
  label,
  value,
  hint,
  color = '$color12',
}: {
  label: string
  value: ReactNode
  hint?: string
  color?: NonNullable<ComponentProps<typeof H3>['color']>
}) {
  return (
    <Card
      elevation={1}
      p="$4"
      flex={1}
      minWidth={168}
      borderWidth={1}
      borderColor="$borderColor"
    >
      <YStack gap="$2">
        <Paragraph
          size="$2"
          color="$color10"
        >
          {label}
        </Paragraph>
        <H3
          size="$7"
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
