'use client'

import { Button, H2, Paragraph, ScrollView, SwitchThemeButton, XStack, YStack } from '@my/ui'
import { useRouter } from 'solito/navigation'
import { Platform } from 'react-native'

const NAV_ITEMS = [
  { label: 'Dashboard', route: '/' },
  { label: 'CSV Yükle', route: '/imports/upload' },
  { label: 'Import Geçmişi', route: '/imports' },
  { label: 'Müşteriler', route: '/customers' },
] as const

export function AdminShell({
  title,
  subtitle,
  children,
}: {
  title: string
  subtitle?: string
  children: React.ReactNode
}) {
  const router = useRouter()
  const web = Platform.OS === 'web'

  return (
    <XStack
      flex={1}
      minHeight="100%"
      bg="$background"
    >
      {web && (
        <YStack
          width={232}
          p="$5"
          gap="$2"
          borderRightWidth={1}
          borderColor="$borderColor"
          bg="$color1"
        >
          <H2
            size="$6"
            pb="$4"
          >
            Veri İçe Aktarma
          </H2>
          {NAV_ITEMS.map((item) => (
            <Button
              key={item.route}
              onPress={() => router.push(item.route)}
              justify="flex-start"
            >
              {item.label}
            </Button>
          ))}
          <YStack flex={1} />
          <SwitchThemeButton />
        </YStack>
      )}

      <YStack
        flex={1}
        minWidth={0}
      >
        <YStack
          px="$5"
          pt="$5"
          pb="$3"
          gap="$1"
        >
          <H2 size="$7">{title}</H2>
          {subtitle ? (
            <Paragraph
              color="$color10"
              size="$3"
            >
              {subtitle}
            </Paragraph>
          ) : null}
        </YStack>

        {!web && (
          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            px="$4"
            pb="$2"
          >
            <XStack gap="$2">
              {NAV_ITEMS.map((item) => (
                <Button
                  key={item.route}
                  size="$3"
                  onPress={() => router.push(item.route)}
                >
                  {item.label}
                </Button>
              ))}
            </XStack>
          </ScrollView>
        )}

        <ScrollView
          flex={1}
          px="$5"
          pb="$6"
          contentContainerStyle={{ paddingBottom: 24 }}
        >
          {children}
        </ScrollView>
      </YStack>
    </XStack>
  )
}
