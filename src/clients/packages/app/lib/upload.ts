import type { UploadFile } from '../api/types'

export const MAX_CSV_BYTES = 512 * 1024 * 1024

export function validateCsvFile(file: Pick<UploadFile, 'name' | 'size'>): string | null {
  if (!/\.csv$/i.test(file.name)) return 'Only .csv files are allowed.'
  if (file.size <= 0) return 'The file appears to be empty.'
  if (file.size > MAX_CSV_BYTES) return 'File size exceeds the 512 MiB limit.'
  return null
}
