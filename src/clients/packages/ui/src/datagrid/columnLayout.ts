import type { DataGridColumn } from './types'

/** Fallback for columns that do not declare a width. */
export const DEFAULT_COLUMN_WIDTH = 150

/** Smallest readable column when the grid stretches to fill the screen. */
export const MIN_COLUMN_WIDTH = 100

/**
 * A declared width is a relative weight on wide screens. On narrow screens the same value is used
 * as a fixed column width so the grid can scroll horizontally instead of squashing the content.
 */
export const getColumnWidth = (column: DataGridColumn): number => {
  const width = column.width
  const parsed = typeof width === 'number' ? width : Number.parseInt(String(width ?? ''), 10)

  return Number.isFinite(parsed) && parsed > 0 ? parsed : DEFAULT_COLUMN_WIDTH
}

export const getColumnMinWidth = (column: DataGridColumn, fluid: boolean): number =>
  fluid ? Math.min(getColumnWidth(column), MIN_COLUMN_WIDTH) : getColumnWidth(column)

/** Width below which the grid must scroll horizontally instead of shrinking its columns. */
export const getTableMinWidth = (columns: DataGridColumn[], fluid: boolean): number =>
  columns.reduce((total, column) => total + getColumnMinWidth(column, fluid), 0)
