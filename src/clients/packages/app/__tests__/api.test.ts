import { describe, expect, it, vi } from 'vitest'
import { ApiClient, ApiError } from '../api/client'
import { getApiEnvironment } from '../api/environment'
import { ImportStatus, isActiveImportStatus } from '../api/types'
import { maskNationalId } from '../lib/format'
import { MAX_CSV_BYTES, validateCsvFile } from '../lib/upload'

function jsonResponse(data: unknown, status = 200): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    headers: new Headers({ 'content-type': 'application/json' }),
    json: async () => data,
    text: async () => JSON.stringify(data),
  } as Response
}

function problemResponse(problem: unknown, status: number): Response {
  return {
    ok: false,
    status,
    headers: new Headers({ 'content-type': 'application/problem+json' }),
    json: async () => problem,
    text: async () => JSON.stringify(problem),
  } as Response
}

describe('ApiClient', () => {
  it('reads stats from the configured API base URL and forwards the API key', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      jsonResponse({
        totalImports: 2,
        completedImports: 1,
        activeImports: 1,
        partiallyCompletedImports: 0,
        failedImports: 0,
        cancelledImports: 0,
        totalRecords: 10,
        processedRecords: 8,
        successfulRecords: 7,
        failedRecords: 1,
        duplicateRecords: 0,
      })
    )
    const api = new ApiClient({
      baseUrl: 'https://api.example.test/',
      apiKey: 'secret',
      fetch: fetchMock,
    })

    const stats = await api.getStats()

    expect(stats.totalImports).toBe(2)
    expect(fetchMock).toHaveBeenCalledWith('https://api.example.test/api/imports/stats', {
      signal: undefined,
      headers: { Accept: 'application/json', 'X-Api-Key': 'secret' },
    })
  })

  it('serializes import filters into the query string', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ items: [], totalCount: 0, page: 2, pageSize: 20 }))
    const api = new ApiClient({ baseUrl: 'https://api.example.test', fetch: fetchMock })

    await api.getImports({
      page: 2,
      pageSize: 20,
      status: ImportStatus.Completed,
      search: 'customer file',
      from: '2026-01-01T00:00:00.000Z',
    })

    const url = fetchMock.mock.calls[0][0] as string
    expect(url).toContain('page=2')
    expect(url).toContain('pageSize=20')
    expect(url).toContain('status=2')
    expect(url).toContain('search=customer+file')
    expect(url).toContain('from=2026-01-01T00%3A00%3A00.000Z')
    expect(url).not.toContain('to=')
  })

  it('uploads CSV files as multipart form data', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ importId: 'job-1', status: 0, message: 'queued' }, 202))
    const api = new ApiClient({ baseUrl: 'https://api.example.test', fetch: fetchMock })
    const blob = new Blob(['Customer ID\nCUST-1\n'], { type: 'text/csv' })

    const result = await api.upload({ file: blob as File, name: 'customers.csv', size: blob.size })

    expect(result.importId).toBe('job-1')
    const init = fetchMock.mock.calls[0][1] as RequestInit
    expect(init.method).toBe('POST')
    expect(init.body).toBeInstanceOf(FormData)
    expect((init.body as FormData).get('file')).not.toBeNull()
  })

  it('throws ApiError with problem details for failed requests', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(
        problemResponse(
          { title: 'Validation failed.', errors: { file: ['CSV dosyası zorunludur.'] } },
          400
        )
      )
    const api = new ApiClient({ baseUrl: 'https://api.example.test', fetch: fetchMock })

    await expect(api.getStats()).rejects.toMatchObject({
      name: 'ApiError',
      status: 400,
      message: 'Validation failed.',
      problem: { errors: { file: ['CSV dosyası zorunludur.'] } },
    })
    await expect(api.getStats()).rejects.toBeInstanceOf(ApiError)
  })

  it('requests CSV error exports with the CSV accept header', async () => {
    const blob = new Blob(['RowNumber,ErrorCode\n'], { type: 'text/csv' })
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      headers: new Headers({ 'content-type': 'text/csv' }),
      blob: async () => blob,
    } as Response)
    const api = new ApiClient({ baseUrl: 'https://api.example.test', fetch: fetchMock })

    const result = await api.downloadErrors('job-1')

    expect(result).toBe(blob)
    expect(fetchMock).toHaveBeenCalledWith(
      'https://api.example.test/api/imports/job-1/errors/export',
      {
        signal: undefined,
        headers: { Accept: 'text/csv' },
      }
    )
  })
})

describe('API environment', () => {
  it('defaults to the standalone Web API and honors public environment overrides', () => {
    const originalNext = process.env.NEXT_PUBLIC_API_URL
    const originalExpo = process.env.EXPO_PUBLIC_API_URL
    try {
      delete process.env.NEXT_PUBLIC_API_URL
      delete process.env.EXPO_PUBLIC_API_URL
      expect(getApiEnvironment().baseUrl).toBe('http://localhost:64430')

      process.env.EXPO_PUBLIC_API_URL = 'http://192.168.1.10:5145'
      expect(getApiEnvironment().baseUrl).toBe('http://192.168.1.10:5145')
    } finally {
      if (originalNext === undefined) delete process.env.NEXT_PUBLIC_API_URL
      else process.env.NEXT_PUBLIC_API_URL = originalNext
      if (originalExpo === undefined) delete process.env.EXPO_PUBLIC_API_URL
      else process.env.EXPO_PUBLIC_API_URL = originalExpo
    }
  })
})

describe('frontend helpers', () => {
  it('validates CSV uploads before sending them', () => {
    expect(validateCsvFile({ name: 'customers.CSV', size: 128 })).toBeNull()
    expect(validateCsvFile({ name: 'customers.xlsx', size: 128 })).toContain('.csv')
    expect(validateCsvFile({ name: 'customers.csv', size: 0 })).toContain('boş')
    expect(validateCsvFile({ name: 'customers.csv', size: MAX_CSV_BYTES + 1 })).toContain('512')
  })

  it('masks national IDs and recognizes active import statuses', () => {
    expect(maskNationalId('12345678901')).toBe('123••••••01')
    expect(isActiveImportStatus(ImportStatus.Pending)).toBe(true)
    expect(isActiveImportStatus(ImportStatus.Processing)).toBe(true)
    expect(isActiveImportStatus(ImportStatus.Completed)).toBe(false)
    expect(isActiveImportStatus(undefined)).toBe(false)
  })
})
