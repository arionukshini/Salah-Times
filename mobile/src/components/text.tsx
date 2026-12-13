import { Text as NativeText, type TextProps } from 'react-native';

import { colors } from '@/theme';

/** Text in the app's color that follows the phone's text size without breaking the layout. */
export function Text({ style, ...props }: TextProps) {
  return <NativeText maxFontSizeMultiplier={1.3} {...props} style={[{ color: colors.ink, fontSize: 16 }, style]} />;
}
