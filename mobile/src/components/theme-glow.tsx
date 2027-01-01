import { StyleSheet, View } from 'react-native';

import type { Theme } from '@/quran/themes';

/** The light of the chosen colors. It comes from two corners and is gone at the edges. */
export function ThemeGlow({ theme }: { theme: Theme }) {
  const light = (share: number) => {
    const [red, green, blue] = [1, 3, 5].map((at) => Number.parseInt(theme.color.slice(at, at + 2), 16));
    return `rgba(${red}, ${green}, ${blue}, ${theme.light * share}) 0%, rgba(${red}, ${green}, ${blue}, 0) 100%`;
  };
  return (
    <View
      pointerEvents="none"
      style={[StyleSheet.absoluteFill, { backgroundImage: `radial-gradient(ellipse 80% 46% at 10% 16%, ${light(1)}), radial-gradient(ellipse 80% 46% at 95% 80%, ${light(0.7)})` }]}
    />
  );
}
