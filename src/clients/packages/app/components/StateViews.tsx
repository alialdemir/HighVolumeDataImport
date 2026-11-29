import { Button, Paragraph, Spinner, YStack } from '@my/ui'
import { errorMessage } from '../lib/format'

export function LoadingView({ label = 'Yükleniyor…' }: { label?: string }) {
  return (
    <YStack
      items="center"
      justify="center"
      gap="$3"
      minHeight={160}
    >
      <Spinner size="large" />
      <Paragraph color="$color10">{label}</Paragraph>
    </YStack>
  )
}

export function EmptyView({ message }: { message: string }) {
  return (
    <YStack
      items="center"
      justify="center"
      minHeight={160}
      p="$5"
    >
      <Paragraph
        color="$color10"
        text="center"
      >
        {message}
      </Paragraph>
    </YStack>
  )
}

export function ErrorView({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <YStack
      items="center"
      justify="center"
      gap="$3"
      minHeight={160}
      p="$5"
    >
      <Paragraph
        color="$red10"
        text="center"
        fontWeight="600"
      >
        {errorMessage(error)}
      </Paragraph>
      {onRetry ? <Button onPress={onRetry}>Tekrar dene</Button> : null}
    </YStack>
  )
}
