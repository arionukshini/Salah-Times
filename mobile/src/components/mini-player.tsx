import { router } from 'expo-router';
import { Platform, Pressable, View } from 'react-native';
import { initialWindowMetrics } from 'react-native-safe-area-context';
import Animated, { FadeInDown, FadeOutDown } from 'react-native-reanimated';

import { Cover } from '@/components/cover';
import { Icon } from '@/components/icon';
import { PlayButton } from '@/components/play-button';
import { Text } from '@/components/text';
import { next, player } from '@/recitations/player';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** From iOS 26 on the tab bar has a place for it. Before that it floats over the page. */
export const FLOATS = Platform.OS !== 'ios' || Number.parseInt(String(Platform.Version), 10) < 26;

const HEIGHT = 58;
const TAB_BAR = 49 + (Platform.OS === 'ios' ? (initialWindowMetrics?.insets.bottom ?? 0) : 34);

/** How much more room a page needs at its end, so that nothing stays under the player. */
export function usePlayerRoom() {
  const shown = useStore(player, (now) => now.current !== null);
  return FLOATS && shown ? HEIGHT + 8 : 0;
}

export function FloatingPlayer() {
  const shown = useStore(player, (now) => now.current !== null);
  if (!FLOATS || !shown) return null;
  return (
    <Animated.View
      entering={FadeInDown.duration(220)}
      exiting={FadeOutDown.duration(160)}
      style={{
        position: 'absolute',
        left: 10,
        right: 10,
        bottom: TAB_BAR + 8,
        height: HEIGHT,
        borderRadius: 20,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: colors.line,
        backgroundColor: colors.raised,
        boxShadow: '0 8px 24px rgba(0, 0, 0, 0.45)',
      }}>
      <MiniPlayer />
    </Animated.View>
  );
}

/** What is playing, on every page. Opens the player. */
export function MiniPlayer({ small = false }: { small?: boolean }) {
  const { say, recitation } = useTexts();
  const item = useStore(player, (now) => now.current);
  const failed = useStore(player, (now) => now.failed);
  if (!item) return null;
  const { full, reciter } = recitation(item);
  const size = small ? 30 : 38;
  return (
    <View style={{ flex: 1, flexDirection: 'row', alignItems: 'center', paddingLeft: small ? 8 : 10, paddingRight: 6 }}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={`${full}, ${reciter}`}
        accessibilityHint={say('Hape luajtësin', 'Open the player')}
        onPress={() => router.push('/luajtesi')}
        style={{ flex: 1, height: '100%', flexDirection: 'row', alignItems: 'center', gap: 10 }}>
        <Cover item={item} size={size} radius={size * 0.26} />
        <View style={{ flex: 1 }}>
          <Text maxFontSizeMultiplier={1.1} numberOfLines={1} style={{ fontSize: small ? 14 : 15, fontWeight: '600' }}>
            {full}
          </Text>
          <Text maxFontSizeMultiplier={1.1} numberOfLines={1} style={{ fontSize: small ? 12 : 13, color: failed ? colors.sky : colors.muted }}>
            {failed ? say('Nuk ka internet', 'No internet') : reciter}
          </Text>
        </View>
      </Pressable>
      <PlayButton size={44} icon={21} color={colors.ink} />
      {!small && (
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={say('Recitimi tjetër', 'Next recitation')}
          onPress={next}
          style={({ pressed }) => ({ width: 42, height: 44, alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.5 : 1 })}>
          <Icon name="next" size={21} color={colors.ink} />
        </Pressable>
      )}
    </View>
  );
}
