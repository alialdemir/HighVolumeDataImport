'use client'

import {
  Button,
  H2,
  Paragraph,
  ScrollView,
  SizableText,
  SwitchThemeButton,
  XStack,
  YStack,
} from '@my/ui'
import { useIsMobile } from './datagrid'
import {
  DatabaseZap,
  FileUp,
  History,
  LayoutDashboard,
  Menu,
  Sparkles,
  UsersRound,
  X,
} from '@tamagui/lucide-icons'
import { useAppPathname } from 'app/navigation/use-app-pathname'
import { useAppRouter } from 'app/navigation/use-app-router'
import { useEffect, useState, type ReactNode } from 'react'
import { Platform } from 'react-native'

const NAV_ITEMS = [
  { label: 'Dashboard', route: '/', icon: LayoutDashboard },
  { label: 'CSV Yükle', route: '/imports/upload', icon: FileUp },
  { label: 'Import Geçmişi', route: '/imports', icon: History },
  { label: 'Müşteriler', route: '/customers', icon: UsersRound },
] as const

function isRouteActive(route: string, pathname: string) {
  if (route === '/') return pathname === '/'
  if (route === '/imports/upload') return pathname.startsWith('/imports/upload')
  if (route === '/imports')
    return (
      pathname === route || (pathname.startsWith('/imports/') && pathname !== '/imports/upload')
    )
  return pathname === route || pathname.startsWith(`${route}/`)
}

function BrandMark({ compact = false }: { compact?: boolean }) {
  return (
    <XStack
      items="center"
      gap={compact ? '$2' : '$3'}
    >
      <YStack
        width={compact ? 36 : 44}
        height={compact ? 36 : 44}
        bg="$green10"
        borderRadius={compact ? 12 : 14}
        items="center"
        justify="center"
        position="relative"
      >
        <DatabaseZap
          size={compact ? 20 : 24}
          color="#fff"
        />
        <YStack
          position="absolute"
          t={-3}
          r={-3}
          width={12}
          height={12}
          bg="$yellow10"
          borderRadius={6}
          borderWidth={2}
          borderColor="$color1"
        />
      </YStack>
      <YStack gap={0}>
        <SizableText
          size={compact ? '$5' : '$6'}
          fontWeight="800"
          color="$color12"
        >
          importly
          <SizableText color="$green10">.</SizableText>
        </SizableText>
        <SizableText
          size="$1"
          color="$color10"
        >
          veri içe aktarma
        </SizableText>
      </YStack>
    </XStack>
  )
}

function NavButton({
  item,
  active,
  onPress,
}: {
  item: (typeof NAV_ITEMS)[number]
  active: boolean
  onPress: () => void
}) {
  const Icon = item.icon

  return (
    <Button
      width="100%"
      justify="flex-start"
      bg={active ? '$green10' : 'transparent'}
      borderWidth={0}
      borderRadius="$4"
      hoverStyle={{ bg: active ? '$green10' : '$color2' }}
      pressStyle={{ bg: active ? '$green10' : '$color3' }}
      onPress={onPress}
    >
      <XStack
        flex={1}
        items="center"
        gap="$3"
      >
        <Icon
          size={18}
          color={active ? '#fff' : '$color10'}
        />
        <SizableText
          flex={1}
          text="left"
          color={active ? '#fff' : '$color12'}
          fontWeight="700"
        >
          {item.label}
        </SizableText>
      </XStack>
    </Button>
  )
}

export function AdminShell({
  title,
  subtitle,
  children,
}: {
  title: string
  subtitle?: string
  children: ReactNode
}) {
  const router = useAppRouter()
  const pathname = useAppPathname()
  const web = Platform.OS === 'web'
  const isMobile = useIsMobile()
  const [menuOpen, setMenuOpen] = useState(false)

  useEffect(() => {
    setMenuOpen(false)
  }, [pathname])

  return (
    <XStack
      flex={1}
      minHeight="100%"
      position="relative"
      bg="$background"
    >
      {web && !isMobile && (
        <YStack
          width={248}
          flexShrink={0}
          p="$4"
          gap="$2"
          borderRightWidth={1}
          borderColor="$borderColor"
          bg="$color1"
        >
          <YStack
            px="$2"
            pb="$6"
          >
            <BrandMark />
          </YStack>

          <SizableText
            px="$3"
            pb="$2"
            size="$1"
            fontWeight="700"
            color="$color10"
          >
            MENÜ
          </SizableText>

          {NAV_ITEMS.map((item) => (
            <NavButton
              key={item.route}
              item={item}
              active={isRouteActive(item.route, pathname)}
              onPress={() => router.push(item.route)}
            />
          ))}

          <YStack flex={1} />

          <YStack
            gap="$2"
            p="$3"
            bg="$color2"
            borderWidth={1}
            borderColor="$borderColor"
            borderRadius="$4"
          >
            <XStack
              items="center"
              gap="$2"
            >
              <Sparkles
                size={16}
                color="$green10"
              />
              <SizableText
                size="$2"
                fontWeight="700"
                color="$color10"
              >
                Görünüm
              </SizableText>
            </XStack>
            <SwitchThemeButton />
          </YStack>
        </YStack>
      )}

      <YStack
        flex={1}
        minWidth={0}
      >
        {isMobile && (
          <XStack
            px="$4"
            pt="$2"
            pb="$1"
            items="center"
            gap="$3"
          >
            <Button
              size="$3"
              variant="outlined"
              borderWidth={1}
              borderColor="$borderColor"
              aria-label="Menüyü aç"
              icon={
                <Menu
                  size={20}
                  color="$color11"
                />
              }
              onPress={() => setMenuOpen(true)}
            />
            <BrandMark compact />
          </XStack>
        )}

        <YStack
          px="$5"
          pt={isMobile ? '$2' : '$5'}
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

        <ScrollView
          flex={1}
          px="$5"
          pb="$6"
          contentContainerStyle={{ paddingBottom: 24 }}
        >
          {children}
        </ScrollView>
      </YStack>

      {isMobile && menuOpen ? (
        <XStack
          position="absolute"
          top={0}
          right={0}
          bottom={0}
          left={0}
          zIndex={100}
        >
          <YStack
            width={272}
            flexShrink={0}
            p="$4"
            gap="$2"
            borderRightWidth={1}
            borderColor="$borderColor"
            bg="$color1"
            elevation="$4"
          >
            <XStack
              items="center"
              justify="space-between"
              gap="$2"
              pb="$6"
            >
              <BrandMark />
              <Button
                size="$3"
                circular
                chromeless
                aria-label="Menüyü kapat"
                icon={
                  <X
                    size={18}
                    color="$color11"
                  />
                }
                onPress={() => setMenuOpen(false)}
              />
            </XStack>

            <SizableText
              px="$3"
              pb="$2"
              size="$1"
              fontWeight="700"
              color="$color10"
            >
              MENÜ
            </SizableText>

            {NAV_ITEMS.map((item) => (
              <NavButton
                key={item.route}
                item={item}
                active={isRouteActive(item.route, pathname)}
                onPress={() => {
                  setMenuOpen(false)
                  router.push(item.route)
                }}
              />
            ))}

            <YStack flex={1} />

            <YStack
              gap="$2"
              p="$3"
              bg="$color2"
              borderWidth={1}
              borderColor="$borderColor"
              borderRadius="$4"
            >
              <XStack
                items="center"
                gap="$2"
              >
                <Sparkles
                  size={16}
                  color="$green10"
                />
                <SizableText
                  size="$2"
                  fontWeight="700"
                  color="$color10"
                >
                  Görünüm
                </SizableText>
              </XStack>
              <SwitchThemeButton />
            </YStack>
          </YStack>

          <YStack
            flex={1}
            bg="$color12"
            opacity={0.45}
            onPress={() => setMenuOpen(false)}
          />
        </XStack>
      ) : null}
    </XStack>
  )
}
