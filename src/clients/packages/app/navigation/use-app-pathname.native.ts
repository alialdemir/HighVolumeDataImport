import { usePathname } from 'expo-router'

export function useAppPathname(): string {
  return usePathname() ?? ''
}
