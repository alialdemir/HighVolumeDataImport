import { SafeAreaView, type SafeAreaViewProps } from 'react-native-safe-area-context'

export function SafeArea({ children, ...props }: SafeAreaViewProps) {
  return (
    <SafeAreaView
      {...props}
      edges={['top']}
    >
      {children}
    </SafeAreaView>
  )
}
