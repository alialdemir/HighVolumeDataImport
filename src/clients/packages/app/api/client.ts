import type {
  ApiProblem,
  Customer,
  CustomerListParams,
  ErrorListParams,
  ImportError,
  ImportJob,
  ImportListParams,
  ImportStats,
  ImportSummary,
  PaginatedResult,
  UploadFile,
  UploadImportResult,
} from './types'

export class ApiError extends Error {
  readonly status: number
  readonly problem: ApiProblem

  constructor(status: number, problem: ApiProblem) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

export interface ApiClientConfig {
  baseUrl: string
  apiKey?: string
  fetch?: typeof fetch
}

type QueryValue = string | number | boolean | undefined | null

function toQueryString(params: Record<string, QueryValue>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === '') continue
    search.set(key, String(value))
  }
  const query = search.toString()
  return query ? `?${query}` : ''
}

async function readProblem(response: Response): Promise<ApiProblem> {
  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('json')) {
    try {
      return (await response.json()) as ApiProblem
    } catch {
      return { title: 'The server returned an unreadable error response.' }
    }
  }
  const text = await response.text()
  return text ? { title: text } : { title: `Request failed with status ${response.status}` }
}

export class ApiClient {
  private readonly baseUrl: string
  private readonly apiKey?: string
  private readonly fetch: typeof fetch

  constructor(config: ApiClientConfig) {
    this.baseUrl = config.baseUrl.replace(/\/+$/, '')
    this.apiKey = config.apiKey
    this.fetch = config.fetch ?? globalThis.fetch.bind(globalThis)
  }

  private url(path: string, params?: Record<string, QueryValue>): string {
    return `${this.baseUrl}${path}${params ? toQueryString(params) : ''}`
  }

  private headers(accept = 'application/json'): Record<string, string> {
    const headers: Record<string, string> = { Accept: accept }
    if (this.apiKey) headers['X-Api-Key'] = this.apiKey
    return headers
  }

  private async request<T>(
    path: string,
    init: RequestInit = {},
    params?: Record<string, QueryValue>
  ): Promise<T> {
    const response = await this.fetch(this.url(path, params), {
      ...init,
      headers: { ...this.headers(), ...init.headers },
    })

    if (!response.ok) throw new ApiError(response.status, await readProblem(response))
    if (response.status === 204) return undefined as T

    const contentType = response.headers.get('content-type') ?? ''
    if (contentType.includes('json')) return (await response.json()) as T
    return (await response.text()) as T
  }

  getStats(signal?: AbortSignal): Promise<ImportStats> {
    return this.request<ImportStats>('/api/imports/stats', { signal })
  }

  getImports(params: ImportListParams, signal?: AbortSignal): Promise<PaginatedResult<ImportJob>> {
    return this.request<PaginatedResult<ImportJob>>(
      '/api/imports/',
      { signal },
      {
        page: params.page,
        pageSize: params.pageSize,
        status: params.status,
        search: params.search,
        from: params.from,
        to: params.to,
      }
    )
  }

  getImport(id: string, signal?: AbortSignal): Promise<ImportJob> {
    return this.request<ImportJob>(`/api/imports/${encodeURIComponent(id)}`, { signal })
  }

  getSummary(id: string, signal?: AbortSignal): Promise<ImportSummary> {
    return this.request<ImportSummary>(`/api/imports/${encodeURIComponent(id)}/summary`, { signal })
  }

  getErrors(
    id: string,
    params: ErrorListParams,
    signal?: AbortSignal
  ): Promise<PaginatedResult<ImportError>> {
    return this.request<PaginatedResult<ImportError>>(
      `/api/imports/${encodeURIComponent(id)}/errors`,
      { signal },
      { page: params.page, pageSize: params.pageSize }
    )
  }

  async downloadErrors(id: string, signal?: AbortSignal): Promise<Blob> {
    const response = await this.fetch(
      this.url(`/api/imports/${encodeURIComponent(id)}/errors/export`),
      {
        signal,
        headers: this.headers('text/csv'),
      }
    )
    if (!response.ok) throw new ApiError(response.status, await readProblem(response))
    return response.blob()
  }

  async upload(file: UploadFile, signal?: AbortSignal): Promise<UploadImportResult> {
    const form = new FormData()
    const payload =
      file.file ?? ({ uri: file.uri, name: file.name, type: file.type } as unknown as Blob)
    form.append('file', payload, file.name)

    return this.request<UploadImportResult>('/api/imports/', { method: 'POST', body: form, signal })
  }

  retry(id: string, signal?: AbortSignal): Promise<ImportJob> {
    return this.request<ImportJob>(`/api/imports/${encodeURIComponent(id)}/retry`, {
      method: 'POST',
      signal,
    })
  }

  cancel(id: string, signal?: AbortSignal): Promise<ImportJob> {
    return this.request<ImportJob>(`/api/imports/${encodeURIComponent(id)}/cancel`, {
      method: 'POST',
      signal,
    })
  }

  getCustomers(
    params: CustomerListParams,
    signal?: AbortSignal
  ): Promise<PaginatedResult<Customer>> {
    return this.request<PaginatedResult<Customer>>(
      '/api/customers/',
      { signal },
      {
        page: params.page,
        pageSize: params.pageSize,
        importJobId: params.importJobId,
        search: params.search,
      }
    )
  }

  getCustomer(customerId: string, signal?: AbortSignal): Promise<Customer> {
    return this.request<Customer>(`/api/customers/${encodeURIComponent(customerId)}`, { signal })
  }
}
