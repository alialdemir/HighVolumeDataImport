'use client'

import { useRouter } from 'next/navigation'

export type AppRouter = {
  push: (href: string) => void
  replace: (href: string) => void
  back: () => void
}

export function useAppRouter(): AppRouter {
  const router = useRouter()

  return {
    push: (href) => router.push(href),
    replace: (href) => router.replace(href),
    back: () => router.back(),
  }
}
