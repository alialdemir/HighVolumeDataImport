import type { ApiClient } from '../../api/client'

export async function downloadErrorReport(id: string, api: ApiClient): Promise<void> {
  const blob = await api.downloadErrors(id)
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = `import-errors-${id}.csv`
  document.body.appendChild(anchor)
  anchor.click()
  anchor.remove()
  URL.revokeObjectURL(url)
}
