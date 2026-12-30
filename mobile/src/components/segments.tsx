import * as Haptics from 'expo-haptics';
import { Pressable, View } from 'react-native';

import { Text } from '@/components/text';
import { colors } from '@/theme';

type Props<T extends string> = { items: { id: T; label: string }[]; chosen: T; onChoose: (id: T) => void };

/** A few choices next to each other. */
export function Segments<T extends string>({ items, chosen, onChoose }: Props<T>) {
  const many = items.length > 3;
  return (
    <View accessibilityRole="tablist" style={{ flexDirection: 'row', padding: 4, borderRadius: 22, backgroundColor: colors.panel, borderWidth: 1, borderColor: colors.line }}>
      {items.map(({ id, label }) => {
        const active = id === chosen;
        return (
          <Pressable
            key={id}
            accessibilityRole="tab"
            accessibilityState={{ selected: active }}
            onPress={() => {
              void Haptics.selectionAsync();
              onChoose(id);
            }}
            style={{ flex: 1, minHeight: 36, paddingHorizontal: many ? 2 : 6, borderRadius: 18, alignItems: 'center', justifyContent: 'center', backgroundColor: active ? colors.accent : 'transparent' }}>
            <Text maxFontSizeMultiplier={1.15} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.8} style={{ fontSize: many ? 14 : 15, fontWeight: '600', color: active ? '#FFFFFF' : colors.muted }}>
              {label}
            </Text>
          </Pressable>
        );
      })}
    </View>
  );
}
