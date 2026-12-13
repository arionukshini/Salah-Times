import { View } from 'react-native';
import Svg, { Path } from 'react-native-svg';

import { Text } from '@/components/text';
import { colors } from '@/theme';

const SHAPE = 'M22 2.5 27.7 8.3H35.7V16.3L41.5 22 35.7 27.7V35.7H27.7L22 41.5 16.3 35.7H8.3V27.7L2.5 22 8.3 16.3V8.3H16.3Z';

/** The surah number in an eight-point star, like the verse marks in a mushaf. */
export function StarNumber({ value }: { value: number }) {
  return (
    <View style={{ width: 44, height: 44, alignItems: 'center', justifyContent: 'center' }}>
      <Svg width={44} height={44} style={{ position: 'absolute' }}>
        <Path d={SHAPE} fill={colors.accentSoft} stroke="rgba(15, 135, 241, 0.6)" strokeWidth={1.2} strokeLinejoin="round" />
      </Svg>
      <Text maxFontSizeMultiplier={1} style={{ fontSize: 14, fontWeight: '600', color: colors.sky, fontVariant: ['tabular-nums'] }}>
        {value}
      </Text>
    </View>
  );
}
