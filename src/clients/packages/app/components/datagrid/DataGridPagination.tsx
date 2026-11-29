'use client'

import { ChevronLeft, ChevronRight } from '@tamagui/lucide-icons'
import { memo, useState } from 'react'
import { Button, ListItem, Popover, SizableText, XStack, YGroup, YStack } from '@my/ui'

interface DataGridPaginationProps {
  page: number
  totalPages: number
  totalCount: number
  pageSize: number
  onPageChange: (page: number) => void
  onPageSizeChange: (pageSize: number) => void
}

const PAGE_SIZES = [5, 10, 20, 50, 100]

export const DataGridPagination = memo(function DataGridPagination({
  page,
  totalPages,
  totalCount,
  pageSize,
  onPageChange,
  onPageSizeChange,
}: DataGridPaginationProps) {
  const [pageSizeOpen, setPageSizeOpen] = useState(false)
  const startItem = totalCount > 0 ? (page - 1) * pageSize + 1 : 0
  const endItem = Math.min(page * pageSize, totalCount)

  if (totalPages <= 0) return null

  return (
    <YStack
      borderTopWidth={1}
      borderColor="$borderColor"
      pt="$3"
      px="$1"
    >
      <XStack
        justify="space-between"
        items="center"
        gap="$2"
        flexWrap="wrap"
        $max-sm={{ justify: 'center' }}
      >
        <XStack
          items="center"
          gap="$2"
        >
          <SizableText
            size="$2"
            color="$color11"
          >
            Göster
          </SizableText>

          <Popover
            open={pageSizeOpen}
            onOpenChange={setPageSizeOpen}
            placement="top-start"
            allowFlip
          >
            <Popover.Trigger asChild>
              <Button
                size="$2"
                variant="outlined"
                minWidth={48}
                px="$2"
                borderWidth={1}
                borderColor="$borderColor"
              >
                <SizableText size="$2">{pageSize}</SizableText>
              </Button>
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
                width={80}
                size="$4"
              >
                {PAGE_SIZES.map((size) => (
                  <YGroup.Item key={size}>
                    <ListItem
                      cursor="pointer"
                      bg="$color1"
                      hoverStyle={{ bg: '$color2' }}
                      pressStyle={{ bg: '$color3' }}
                      onPress={() => {
                        onPageSizeChange(size)
                        setPageSizeOpen(false)
                      }}
                    >
                      <ListItem.Text
                        grow={1}
                        color={size === pageSize ? '$green10' : '$color11'}
                        fontWeight={size === pageSize ? '700' : '400'}
                      >
                        <SizableText
                          size="$3"
                          color={size === pageSize ? '$green10' : '$color11'}
                        >
                          {size}
                        </SizableText>
                      </ListItem.Text>
                    </ListItem>
                  </YGroup.Item>
                ))}
              </YGroup>
            </Popover.Content>
          </Popover>

          <SizableText
            size="$2"
            color="$color11"
          >
            {startItem}–{endItem} / {totalCount}
          </SizableText>
        </XStack>

        <XStack
          items="center"
          gap="$2"
          flexWrap="wrap"
          justify="center"
        >
          <Button
            size="$2"
            variant="outlined"
            borderWidth={1}
            borderColor="$borderColor"
            onPress={() => onPageChange(page - 1)}
            disabled={page <= 1}
            opacity={page <= 1 ? 0.5 : 1}
          >
            <ChevronLeft
              size={16}
              color="$color11"
            />
          </Button>

          <XStack
            items="center"
            gap="$1"
          >
            {Array.from({ length: Math.min(5, totalPages) }, (_, i) => {
              let pageNum: number
              if (totalPages <= 5) {
                pageNum = i + 1
              } else if (page <= 3) {
                pageNum = i + 1
              } else if (page >= totalPages - 2) {
                pageNum = totalPages - 4 + i
              } else {
                pageNum = page - 2 + i
              }

              const active = page === pageNum

              return (
                <Button
                  key={pageNum}
                  size="$2"
                  borderWidth={1}
                  borderColor="$borderColor"
                  bg={active ? '$green10' : '$color1'}
                  onPress={() => onPageChange(pageNum)}
                  minWidth={32}
                >
                  <SizableText
                    size="$2"
                    color={active ? '#fff' : '$color12'}
                  >
                    {pageNum}
                  </SizableText>
                </Button>
              )
            })}
          </XStack>

          <Button
            size="$2"
            variant="outlined"
            borderWidth={1}
            borderColor="$borderColor"
            onPress={() => onPageChange(page + 1)}
            disabled={page >= totalPages}
            opacity={page >= totalPages ? 0.5 : 1}
          >
            <ChevronRight
              size={16}
              color="$color11"
            />
          </Button>
        </XStack>
      </XStack>
    </YStack>
  )
})
