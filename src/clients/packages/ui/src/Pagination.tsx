import { Button, SizableText, XStack } from 'tamagui'

const numberFormatter = new Intl.NumberFormat('en-US')
const formatNumber = (value: number) => numberFormatter.format(value)

export function Pagination({
  page,
  pageSize,
  totalCount,
  onChange,
}: {
  page: number
  pageSize: number
  totalCount: number
  onChange: (page: number) => void
}) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  const start = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const end = Math.min(page * pageSize, totalCount)

  return (
    <XStack
      items="center"
      justify="space-between"
      flexWrap="wrap"
      gap="$3"
      py="$3"
    >
      <SizableText
        size="$2"
        color="$color10"
      >
        {formatNumber(start)}–{formatNumber(end)} / {formatNumber(totalCount)}
      </SizableText>
      <XStack
        gap="$2"
        items="center"
      >
        <Button
          size="$3"
          disabled={page <= 1}
          onPress={() => onChange(page - 1)}
        >
          Previous
        </Button>
        <SizableText size="$2">
          {page} / {totalPages}
        </SizableText>
        <Button
          size="$3"
          disabled={page >= totalPages}
          onPress={() => onChange(page + 1)}
        >
          Next
        </Button>
      </XStack>
    </XStack>
  )
}
