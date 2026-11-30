import { Platform } from 'react-native'

/** Web expects `aria-label`; native keeps `accessibilityLabel` without leaking it into the DOM. */
export function gridLabelProps(label: string) {
  return Platform.OS === 'web'
    ? ({ 'aria-label': label } as const)
    : ({ accessibilityLabel: label } as const)
}
