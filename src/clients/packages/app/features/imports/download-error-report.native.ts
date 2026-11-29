import { File, Paths } from 'expo-file-system'
import * as Sharing from 'expo-sharing'
import type { ApiClient } from '../../api/client'
import { getApiEnvironment } from '../../api/environment'

export async function downloadErrorReport(id: string, _api: ApiClient): Promise<void> {
  const { baseUrl, apiKey } = getApiEnvironment()
  const url = `${baseUrl.replace(/\/+$/, '')}/api/imports/${encodeURIComponent(id)}/errors/export`
  const headers = apiKey ? { 'X-Api-Key': apiKey } : undefined
  const file = await File.downloadFileAsync(url, new File(Paths.cache, `import-errors-${id}.csv`), {
    headers,
    idempotent: true,
  })

  await Sharing.shareAsync(file.uri, {
    mimeType: 'text/csv',
    dialogTitle: `Error report: ${id}`,
  })
}
