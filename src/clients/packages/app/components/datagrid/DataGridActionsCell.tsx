'use client'

import { MoreVertical } from '@tamagui/lucide-icons'
import { isValidElement, memo, useMemo, useState } from 'react'
import { Button, ListItem, Popover, SizableText, YGroup } from '@my/ui'
import { gridLabelProps } from './a11y'
import type { DataGridAction } from './types'

const MENU_WIDTH = 200

interface DataGridActionsCellProps<TData> {
  row: TData
  actions: DataGridAction<TData>[]
}

const resolveText = <TData,>(action: DataGridAction<TData>, row: TData) =>
  typeof action.text === 'function' ? action.text(row) : action.text

const resolveDisabled = <TData,>(action: DataGridAction<TData>, row: TData) =>
  typeof action.disabled === 'function' ? action.disabled(row) : Boolean(action.disabled)

const renderIcon = <TData,>(action: DataGridAction<TData>, color: string) => {
  if (isValidElement(action.icon)) return action.icon
  if (typeof action.icon === 'function') {
    const Icon = action.icon as React.ComponentType<{ size?: number; color?: string }>
    return (
      <Icon
        size={16}
        color={color}
      />
    )
  }

  return null
}

export const DataGridActionsCell = memo(
  <TData,>({ row, actions }: DataGridActionsCellProps<TData>) => {
    const [open, setOpen] = useState(false)

    const items = useMemo(() => actions.filter((action) => !action.hidden?.(row)), [actions, row])

    if (items.length === 0) return null

    return (
      <Popover
        open={open}
        onOpenChange={setOpen}
        placement="bottom-end"
        allowFlip
      >
        <Popover.Trigger asChild>
          <Button
            size="$2"
            circular
            chromeless
            icon={<MoreVertical size={16} />}
            {...gridLabelProps('Satır işlemleri')}
            onPress={(event: unknown) =>
              (event as { stopPropagation?: () => void } | undefined)?.stopPropagation?.()
            }
          />
        </Popover.Trigger>

        <Popover.Content
          p={0}
          borderRadius="$4"
          overflow="hidden"
          borderWidth={1}
          borderColor="$borderColor"
          elevation="$2"
        >
          <YGroup
            width={MENU_WIDTH}
            size="$4"
          >
            {items.map((action, index) => {
              const disabled = resolveDisabled(action, row)
              const text = resolveText(action, row)

              return (
                <YGroup.Item key={`${text}-${index}`}>
                  <ListItem
                    gap="$3"
                    disabled={disabled}
                    cursor={disabled ? 'default' : 'pointer'}
                    hoverStyle={{ bg: '$color2' }}
                    pressStyle={{ bg: '$color3' }}
                    onPress={(event: unknown) => {
                      ;(event as { stopPropagation?: () => void } | undefined)?.stopPropagation?.()
                      setOpen(false)
                      if (!disabled) action.onPress(row)
                    }}
                    bg="$color1"
                  >
                    {renderIcon(action, '$color10')}
                    <ListItem.Text
                      color="$color12"
                      grow={1}
                    >
                      <SizableText size="$3">{text}</SizableText>
                    </ListItem.Text>
                  </ListItem>
                </YGroup.Item>
              )
            })}
          </YGroup>
        </Popover.Content>
      </Popover>
    )
  }
)

DataGridActionsCell.displayName = 'DataGridActionsCell'
