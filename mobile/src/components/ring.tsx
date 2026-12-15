import { View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';

import { Icon } from '@/components/icon';
import { colors } from '@/theme';

/** How much of a download is there, around the button that stops it. */
export function Ring({ value, size }: { value: number; size: number }) {
  const thick = 2.2;
  const radius = (size - thick) / 2;
  const length = 2 * Math.PI * radius;
  const circle = { cx: size / 2, cy: size / 2, r: radius, strokeWidth: thick, fill: 'none' };
  return (
    <View style={{ width: size, height: size, alignItems: 'center', justifyContent: 'center' }}>
      <Svg width={size} height={size} style={{ position: 'absolute', transform: [{ rotate: '-90deg' }] }}>
        <Circle {...circle} stroke="rgba(104, 188, 255, 0.25)" />
        {value > 0 && <Circle {...circle} stroke={colors.sky} strokeLinecap="round" strokeDasharray={`${length * value} ${length}`} />}
      </Svg>
      <Icon name="stop" size={size * 0.4} color={colors.sky} />
    </View>
  );
}
