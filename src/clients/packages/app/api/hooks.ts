import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { CustomerListParams, ErrorListParams, ImportListParams, UploadFile } from './types'
import { isActiveImportStatus } from './types'
import { useApi } from '../provider/ApiProvider'

export const queryKeys = {
  stats: ['imports', 'stats'] as const,
  imports: (params: ImportListParams) => ['imports', 'list', params] as const,
  import: (id: string) => ['imports', 'detail', id] as const,
  summary: (id: string) => ['imports', 'summary', id] as const,
  errors: (id: string, params: ErrorListParams) => ['imports', 'errors', id, params] as const,
  customers: (params: CustomerListParams) => ['customers', 'list', params] as const,
  customer: (customerId: string) => ['customers', 'detail', customerId] as const,
}

const POLL_INTERVAL_MS = 2_000

export function useImportStats() {
  const api = useApi()
  return useQuery({ queryKey: queryKeys.stats, queryFn: ({ signal }) => api.getStats(signal) })
}

export function useImports(params: ImportListParams) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.imports(params),
    queryFn: ({ signal }) => api.getImports(params, signal),
    placeholderData: (previous) => previous,
  })
}

export function useImport(id: string, enabled = true) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.import(id),
    queryFn: ({ signal }) => api.getImport(id, signal),
    enabled,
    refetchInterval: (query) =>
      isActiveImportStatus(query.state.data?.status) ? POLL_INTERVAL_MS : false,
  })
}

export function useImportSummary(id: string, enabled = true) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.summary(id),
    queryFn: ({ signal }) => api.getSummary(id, signal),
    enabled,
    refetchInterval: (query) =>
      isActiveImportStatus(query.state.data?.status) ? POLL_INTERVAL_MS : false,
  })
}

export function useImportErrors(id: string, params: ErrorListParams, enabled = true) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.errors(id, params),
    queryFn: ({ signal }) => api.getErrors(id, params, signal),
    enabled,
    placeholderData: (previous) => previous,
  })
}

export function useCustomers(params: CustomerListParams) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.customers(params),
    queryFn: ({ signal }) => api.getCustomers(params, signal),
    placeholderData: (previous) => previous,
  })
}

export function useCustomer(customerId: string, enabled = true) {
  const api = useApi()
  return useQuery({
    queryKey: queryKeys.customer(customerId),
    queryFn: ({ signal }) => api.getCustomer(customerId, signal),
    enabled,
  })
}

export function useUploadImport() {
  const api = useApi()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (file: UploadFile) => api.upload(file),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.stats }),
        queryClient.invalidateQueries({ queryKey: ['imports', 'list'] }),
      ])
    },
  })
}

export function useRetryImport() {
  const api = useApi()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => api.retry(id),
    onSuccess: async (result) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.import(result.id) }),
        queryClient.invalidateQueries({ queryKey: queryKeys.summary(result.id) }),
        queryClient.invalidateQueries({ queryKey: queryKeys.stats }),
        queryClient.invalidateQueries({ queryKey: ['imports', 'list'] }),
      ])
    },
  })
}

export function useCancelImport() {
  const api = useApi()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => api.cancel(id),
    onSuccess: async (result) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.import(result.id) }),
        queryClient.invalidateQueries({ queryKey: queryKeys.summary(result.id) }),
        queryClient.invalidateQueries({ queryKey: queryKeys.stats }),
        queryClient.invalidateQueries({ queryKey: ['imports', 'list'] }),
      ])
    },
  })
}
