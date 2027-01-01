import { View } from 'react-native';

import { Text } from '@/components/text';
import { colors } from '@/theme';

/** The surah number in an eight-point star, like the verse marks in a mushaf. Two squares, because a drawing in each row is slow to scroll. */
export function StarNumber({ value, size = 36 }: { value: number; size?: number }) {
  const side = size * 0.7;
  const square = { position: 'absolute', width: side, height: side, borderRadius: side * 0.18, borderCurve: 'continuous', backgroundColor: '#0B2C4D' } as const;
  return (
    <View style={{ width: size, height: size, alignItems: 'center', justifyContent: 'center' }}>
      <View style={square} />
      <View style={[square, { transform: [{ rotate: '45deg' }] }]} />
      <Text maxFontSizeMultiplier={1} style={{ fontSize: Math.round(size * 0.36), fontWeight: '600', color: colors.sky, fontVariant: ['tabular-nums'] }}>
        {value}
      </Text>
    </View>
  );
}
