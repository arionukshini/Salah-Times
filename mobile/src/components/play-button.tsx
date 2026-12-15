import * as Haptics from 'expo-haptics';
import { ActivityIndicator, Pressable, View } from 'react-native';

import { Icon } from '@/components/icon';
import { useLate } from '@/hooks/use-late';
import { player, toggle } from '@/recitations/player';
import { useStore } from '@/store';
import { useTexts } from '@/texts';

type Props = { size: number; icon: number; color: string; background?: string };

/** Play or pause. Turns while the sound is still on its way. */
export function PlayButton({ size, icon, color, background }: Props) {
  const { say } = useTexts();
  const playing = useStore(player, (now) => now.playing);
  const loading = useLate(useStore(player, (now) => now.loading));
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={playing ? say('Pauzë', 'Pause') : say('Luaj', 'Play')}
      accessibilityState={{ busy: loading }}
      onPress={() => {
        void Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light);
        toggle();
      }}
      style={({ pressed }) => ({
        width: size,
        height: size,
        borderRadius: size / 2,
        backgroundColor: background,
        alignItems: 'center',
        justifyContent: 'center',
        opacity: pressed ? 0.6 : 1,
      })}>
      {loading ? (
        <ActivityIndicator color={color} size={icon > 30 ? 'large' : 'small'} />
      ) : (
        // The triangle looks off the middle when it is in the middle.
        <View style={{ marginLeft: playing ? 0 : icon * 0.1 }}>
          <Icon name={playing ? 'pause' : 'play'} size={icon} color={color} />
        </View>
      )}
    </Pressable>
  );
}
