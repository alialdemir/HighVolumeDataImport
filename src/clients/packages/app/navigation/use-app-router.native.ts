import { useRouter } from 'expo-router'

export type AppRouter = {
  push: (href: string) => void
  replace: (href: string) => void
  back: () => void
}

export function useAppRouter(): AppRouter {
  const router = useRouter()

  return {
    push: (href) => router.push(href as Parameters<typeof router.push>[0]),
    replace: (href) => router.replace(href as Parameters<typeof router.replace>[0]),
    back: () => router.back(),
  }
}
