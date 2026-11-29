'use client'

import { Button, Paragraph, YStack } from '@my/ui'
import { ChevronLeft } from '@tamagui/lucide-icons'
import { useAppRouter } from 'app/navigation/use-app-router'

export function UserDetailScreen({ id }: { id: string }) {
  const router = useAppRouter()
  if (!id) {
    return null
  }
  return (
    <YStack
      flex={1}
      justify="center"
      items="center"
      gap="$4"
      bg="$background"
    >
      <Paragraph
        text="center"
        fontWeight="700"
        color="$blue10"
      >{`User ID: ${id}`}</Paragraph>
      <Button
        icon={ChevronLeft}
        onPress={() => router.back()}
      >
        Dashboard
      </Button>
    </YStack>
  )
}
