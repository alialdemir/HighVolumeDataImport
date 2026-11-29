import { ImportStatus } from '../api/types'

export function formatNumber(value: number): string {
  return new Intl.NumberFormat('en-US').format(value)
}

export function formatBytes(bytes: number): string {
  if (bytes <= 0) return '0 B'
  const units = ['B', 'KiB', 'MiB', 'GiB', 'TiB']
  const exponent = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1)
  const scaled = bytes / 1024 ** exponent
  const digits = exponent === 0 || scaled >= 100 ? 0 : 1
  return `${scaled.toFixed(digits)} ${units[exponent]}`
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat('en-US', {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date)
}

export function formatDuration(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined || !Number.isFinite(seconds)) return '—'
  if (seconds < 60) return `${seconds.toFixed(1)} s`
  const minutes = Math.floor(seconds / 60)
  const remainder = Math.floor(seconds % 60)
  return `${minutes} m ${remainder} s`
}

export function formatRate(recordsPerSecond: number | null | undefined): string {
  if (
    recordsPerSecond === null ||
    recordsPerSecond === undefined ||
    !Number.isFinite(recordsPerSecond)
  ) {
    return '—'
  }
  return `${formatNumber(Math.round(recordsPerSecond))} records/s`
}

export function statusLabel(status: ImportStatus): string {
  switch (status) {
    case ImportStatus.Pending:
      return 'Pending'
    case ImportStatus.Processing:
      return 'Processing'
    case ImportStatus.Completed:
      return 'Completed'
    case ImportStatus.PartiallyCompleted:
      return 'Partially completed'
    case ImportStatus.Failed:
      return 'Failed'
    case ImportStatus.Cancelled:
      return 'Cancelled'
    default:
      return 'Unknown'
  }
}

export type StatusColor = '$color8' | '$blue10' | '$green10' | '$orange10' | '$red10' | '$color9'

export function statusColor(status: ImportStatus): StatusColor {
  switch (status) {
    case ImportStatus.Pending:
      return '$color8'
    case ImportStatus.Processing:
      return '$blue10'
    case ImportStatus.Completed:
      return '$green10'
    case ImportStatus.PartiallyCompleted:
      return '$orange10'
    case ImportStatus.Failed:
      return '$red10'
    case ImportStatus.Cancelled:
      return '$color9'
    default:
      return '$color8'
  }
}

export function errorMessage(error: unknown): string {
  if (error instanceof Error) return error.message
  if (typeof error === 'string') return error
  return 'An unexpected error occurred.'
}
