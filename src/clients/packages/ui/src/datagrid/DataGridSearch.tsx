'use client'

import { Search, X } from '@tamagui/lucide-icons'
import { memo, useCallback, useRef, useState } from 'react'
import { Button, Input, XStack } from 'tamagui'
import { gridLabelProps } from './a11y'

interface DataGridSearchProps {
  value: string
  onChange: (value: string) => void
  placeholder?: string
  /** Width the input grows to once the search icon is pressed. */
  expandedWidth?: number
}

/** The input is collapsed by default and slides open from the icon towards the right. */
export const DataGridSearch = memo(function DataGridSearch({
  value,
  onChange,
  placeholder = 'Search...',
  expandedWidth = 220,
}: DataGridSearchProps) {
  const inputRef = useRef<any>(null)
  const [isOpen, setIsOpen] = useState(Boolean(value))

  const toggle = useCallback(() => {
    if (isOpen) {
      // Closing throws away the term so the grid is not left filtered by a hidden input.
      if (value) onChange('')
      inputRef.current?.blur?.()
      setIsOpen(false)
      return
    }

    // The input only exists once the container has width, so focus after the state flush.
    setIsOpen(true)
    setTimeout(() => inputRef.current?.focus?.(), 0)
  }, [isOpen, value, onChange])

  const handleBlur = useCallback(() => {
    if (!value) setIsOpen(false)
  }, [value])

  return (
    <XStack
      items="center"
      gap={isOpen ? '$2' : 0}
    >
      <XStack
        width={isOpen ? expandedWidth : 0}
        opacity={isOpen ? 1 : 0}
        overflow="hidden"
        pointerEvents={isOpen ? 'auto' : 'none'}
      >
        <Input
          ref={inputRef}
          value={value}
          onChangeText={onChange}
          onBlur={handleBlur}
          placeholder={placeholder}
          {...gridLabelProps(placeholder)}
          borderWidth={1}
          borderRadius="$4"
          borderColor="$borderColor"
          bg="$color1"
          px="$2"
          height="$4"
          width={expandedWidth}
        />
      </XStack>

      <Button
        size="$4"
        variant="outlined"
        borderWidth={1}
        borderColor="$borderColor"
        {...gridLabelProps(isOpen ? 'Close search' : 'Open search')}
        icon={
          isOpen ? (
            <X
              size={18}
              color="$color11"
            />
          ) : (
            <Search
              size={18}
              color="$color11"
            />
          )
        }
        onPress={toggle}
      />
    </XStack>
  )
})
