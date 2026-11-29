'use client'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { createContext, type ReactNode, useContext, useState } from 'react'
import type { ApiClient } from '../api/client'
import { createApiClientFromEnvironment } from '../api/environment'

const ApiContext = createContext<ApiClient | null>(null)

export function ApiProvider({ children, client }: { children: ReactNode; client?: ApiClient }) {
  const [queryClient] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            staleTime: 5_000,
            retry: 1,
            refetchOnWindowFocus: false,
          },
          mutations: { retry: 0 },
        },
      })
  )
  const [defaultClient] = useState(() => client ?? createApiClientFromEnvironment())

  return (
    <QueryClientProvider client={queryClient}>
      <ApiContext.Provider value={defaultClient}>{children}</ApiContext.Provider>
    </QueryClientProvider>
  )
}

export function useApi(): ApiClient {
  const client = useContext(ApiContext)
  if (!client) throw new Error('useApi must be used inside ApiProvider')
  return client
}
