export enum ImportStatus {
  Pending = 0,
  Processing = 1,
  Completed = 2,
  PartiallyCompleted = 3,
  Failed = 4,
  Cancelled = 5,
}

export enum ImportErrorType {
  Validation = 0,
  Duplicate = 1,
  Parse = 2,
  Database = 3,
  Unexpected = 4,
}

export interface ImportJob {
  id: string
  fileName: string
  fileSize: number
  status: ImportStatus
  totalRecords: number
  processedRecords: number
  successfulRecords: number
  failedRecords: number
  duplicateRecords: number
  currentBatch: number
  startedAt: string | null
  completedAt: string | null
  createdAt: string
  errorMessage: string | null
}

export interface ImportSummary {
  id: string
  status: ImportStatus
  totalRecords: number
  processedRecords: number
  successfulRecords: number
  failedRecords: number
  duplicateRecords: number
  currentBatch: number
  startedAt: string | null
  completedAt: string | null
  durationSeconds: number | null
  recordsPerSecond: number | null
  progressPercent: number | null
  errorMessage: string | null
}

export interface ImportStats {
  totalImports: number
  completedImports: number
  activeImports: number
  partiallyCompletedImports: number
  failedImports: number
  cancelledImports: number
  totalRecords: number
  processedRecords: number
  successfulRecords: number
  failedRecords: number
  duplicateRecords: number
}

export interface ImportError {
  id: number
  importJobId: string
  rowNumber: number
  errorType: ImportErrorType
  errorCode: string
  errorMessage: string
  rawData: string | null
  createdAt: string
}

export interface Customer {
  id: number
  customerId: string
  firstName: string
  lastName: string
  nationalId: string
  email: string
  phone: string | null
  birthDate: string | null
  createdDate: string
  importedAt: string
}

export interface UploadImportResult {
  importId: string
  status: ImportStatus
  message: string
}

export interface PaginatedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}

export interface ImportListParams {
  page: number
  pageSize: number
  status?: ImportStatus
  search?: string
  from?: string
  to?: string
}

export interface CustomerListParams {
  page: number
  pageSize: number
  importJobId?: string
  search?: string
}

export interface ErrorListParams {
  page: number
  pageSize: number
}

export interface UploadFile {
  name: string
  size: number
  type?: string
  /** Web File instances are passed directly; native picks use a content URI. */
  file?: File
  uri?: string
}

export interface ApiProblem {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

export const ACTIVE_IMPORT_STATUSES: ReadonlySet<ImportStatus> = new Set([
  ImportStatus.Pending,
  ImportStatus.Processing,
])

export const TERMINAL_IMPORT_STATUSES: ReadonlySet<ImportStatus> = new Set([
  ImportStatus.Completed,
  ImportStatus.PartiallyCompleted,
  ImportStatus.Failed,
  ImportStatus.Cancelled,
])

export function isActiveImportStatus(status: ImportStatus | undefined): boolean {
  return status !== undefined && ACTIVE_IMPORT_STATUSES.has(status)
}
