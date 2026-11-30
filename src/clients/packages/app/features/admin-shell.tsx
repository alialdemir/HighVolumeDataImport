'use client'

import { AdminShell as UiAdminShell } from '@my/ui'
import { useAppPathname } from 'app/navigation/use-app-pathname'
import { useAppRouter } from 'app/navigation/use-app-router'
import type { ComponentProps } from 'react'

type AdminShellProps = Omit<ComponentProps<typeof UiAdminShell>, 'pathname' | 'onNavigate'>

/** Supplies the host app's router to the router-agnostic UI shell. */
export function AdminShell(props: AdminShellProps) {
  const pathname = useAppPathname()
  const router = useAppRouter()

  return (
    <UiAdminShell
      {...props}
      pathname={pathname}
      onNavigate={(href) => router.push(href)}
    />
  )
}
