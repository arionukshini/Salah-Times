import type { ReactNode } from 'react';
import { View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';

import { colors } from '@/theme';

/** How much of something is done, around what stands in it. Full when all of it is. */
export function ShareRing({ share, size, thick = 2.5, children }: { share: number; size: number; thick?: number; children?: ReactNode }) {
  const radius = (size - thick) / 2;
  const length = 2 * Math.PI * radius;
  const circle = { cx: size / 2, cy: size / 2, r: radius, strokeWidth: thick };
  return (
    <View style={{ width: size, height: size, alignItems: 'center', justifyContent: 'center' }}>
      <Svg width={size} height={size} style={{ position: 'absolute', transform: [{ rotate: '-90deg' }] }}>
        <Circle {...circle} fill={share >= 1 ? colors.accent : 'none'} stroke={share >= 1 ? colors.accent : 'rgba(104, 188, 255, 0.2)'} />
        {share > 0 && share < 1 && <Circle {...circle} fill="none" stroke={colors.sky} strokeLinecap="round" strokeDasharray={`${length * share} ${length}`} />}
      </Svg>
      {children}
    </View>
  );
}
