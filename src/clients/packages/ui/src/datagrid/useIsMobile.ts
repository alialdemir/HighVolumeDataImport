'use client'

import { useEffect, useState } from 'react'
import { Platform } from 'react-native'
import { useMedia } from 'tamagui'

/** Native screens always use the compact layout. On web, `sm` is a min-width breakpoint (640px). */
export function useIsMobile() {
  const media = useMedia()
  const [mounted, setMounted] = useState(false)

  useEffect(() => {
    setMounted(true)
  }, [])

  if (Platform.OS !== 'web') return true
  if (!mounted) return false

  return !media.sm
}
