import type { ReactNode } from 'react'

export type SortOrder = 'asc' | 'desc'

export type DataGridColumnType = 'text' | 'boolean' | 'copy' | 'date' | 'actions'

export interface DataGridAction<TData> {
  text: string | ((row: TData) => string)
  icon?: any
  onPress: (row: TData) => void
  disabled?: boolean | ((row: TData) => boolean)
  hidden?: (row: TData) => boolean
}

export interface DataGridColumn<TKey extends string = string> {
  key: TKey
  label: string
  /** Relative weight on wide screens, fixed pixel width on narrow screens. */
  width?: number
  sortable?: boolean
  type?: DataGridColumnType
  render?: (value: unknown, row: any) => ReactNode
  trueText?: string
  falseText?: string
  copyLabel?: string
  actions?: DataGridAction<any>[]
}
