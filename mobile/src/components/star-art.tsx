import { Image } from 'expo-image';
import { StyleSheet, View } from 'react-native';

import { Fade } from '@/components/fade';
import { colors } from '@/theme';

/**
 * Eight-point star tiling on a blue gradient. Stands in for pictures until there are real ones.
 * The stars are one picture that all of them share, because to draw the lines each time makes a page open slowly.
 */
export function StarArt({ seed, bright = false }: { seed: number; bright?: boolean }) {
  return (
    <View style={[StyleSheet.absoluteFill, { overflow: 'hidden', backgroundImage: 'linear-gradient(135deg, #0B3A6B 0%, #0A2340 55%, #091523 100%)' }]} pointerEvents="none">
      <View style={[StyleSheet.absoluteFill, { alignItems: 'center', justifyContent: 'center' }]}>
        <Image
          source={require('../../assets/stars.png')}
          cachePolicy="memory-disk"
          allowDownscaling={false}
          accessible={false}
          // Wide enough to fill the corners when it is turned.
          style={{ width: '167%', aspectRatio: 1, flexShrink: 0, opacity: 0.13, transform: [{ rotate: `${(seed * 37) % 90}deg` }, { scale: 1 + (seed % 3) * 0.2 }] }}
        />
      </View>
      <Fade show={bright}>
        <View style={{ flex: 1, backgroundColor: colors.accent, opacity: 0.7 }} />
      </Fade>
    </View>
  );
}
