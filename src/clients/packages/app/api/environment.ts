import { ApiClient } from './client'

const DEFAULT_API_URL = 'http://localhost:64430'

export function getApiEnvironment(): { baseUrl: string; apiKey?: string } {
  const baseUrl =
    process.env.NEXT_PUBLIC_API_URL ?? process.env.EXPO_PUBLIC_API_URL ?? DEFAULT_API_URL
  const apiKey = process.env.NEXT_PUBLIC_API_KEY ?? process.env.EXPO_PUBLIC_API_KEY
  return { baseUrl, apiKey }
}

export function createApiClientFromEnvironment(): ApiClient {
  return new ApiClient(getApiEnvironment())
}
