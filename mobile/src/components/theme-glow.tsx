import { useId } from 'react';
import { StyleSheet, View } from 'react-native';
import Svg, { Defs, RadialGradient, Rect, Stop } from 'react-native-svg';

import type { Theme } from '@/quran/themes';

/** The light of the chosen colors. It comes from two corners and is gone at the edges. */
export function ThemeGlow({ theme }: { theme: Theme }) {
  const id = useId().replace(/[^a-zA-Z0-9]/g, '');
  return (
    <View style={StyleSheet.absoluteFill} pointerEvents="none">
      <Svg width="100%" height="100%">
        <Defs>
          <RadialGradient id={`${id}a`} cx="10%" cy="16%" rx="80%" ry="46%">
            <Stop offset={0} stopColor={theme.color} stopOpacity={theme.light} />
            <Stop offset={1} stopColor={theme.color} stopOpacity={0} />
          </RadialGradient>
          <RadialGradient id={`${id}b`} cx="95%" cy="80%" rx="80%" ry="46%">
            <Stop offset={0} stopColor={theme.color} stopOpacity={theme.light * 0.7} />
            <Stop offset={1} stopColor={theme.color} stopOpacity={0} />
          </RadialGradient>
        </Defs>
        <Rect width="100%" height="100%" fill={`url(#${id}a)`} />
        <Rect width="100%" height="100%" fill={`url(#${id}b)`} />
      </Svg>
    </View>
  );
}
