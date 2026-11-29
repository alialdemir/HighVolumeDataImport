import type { UploadFile } from '../api/types'

export const MAX_CSV_BYTES = 512 * 1024 * 1024

export function validateCsvFile(file: Pick<UploadFile, 'name' | 'size'>): string | null {
  if (!/\.csv$/i.test(file.name)) return 'Yalnızca .csv dosyaları yükleyebilirsiniz.'
  if (file.size <= 0) return 'Dosya boş görünüyor.'
  if (file.size > MAX_CSV_BYTES) return 'Dosya boyutu 512 MiB sınırını aşıyor.'
  return null
}
