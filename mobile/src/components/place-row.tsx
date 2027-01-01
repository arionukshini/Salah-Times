import { Pressable, View, type ViewStyle } from 'react-native';

import { Icon } from '@/components/icon';
import { StarNumber } from '@/components/star-number';
import { Text } from '@/components/text';
import { ARABIC, colors } from '@/theme';

type Props = {
  number: number;
  name: string;
  note: string;
  arabic: string;
  /** The one that is read, or the ones that were chosen. */
  marked?: boolean;
  /** With a check in place of the Arabic name. */
  checked?: boolean;
  onPress: () => void;
};

const look = (chosen: boolean, pressed: boolean): ViewStyle => ({
  flexDirection: 'row',
  alignItems: 'center',
  borderRadius: 14,
  borderCurve: 'continuous',
  borderWidth: 1,
  borderColor: chosen ? colors.accent : colors.line,
  backgroundColor: chosen ? colors.accentSoft : pressed ? colors.raised : colors.panel,
});

/** A surah, a juz or a verse in a list. */
export function PlaceRow({ number, name, note, arabic, marked = false, checked = false, onPress }: Props) {
  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={`${number}, ${name}, ${note}`}
      accessibilityState={{ selected: marked || checked }}
      style={({ pressed }) => [look(marked || checked, pressed), { gap: 10, minHeight: 52, paddingLeft: 8, paddingRight: 14 }]}>
      <StarNumber value={number} />
      <View style={{ flex: 1 }}>
        <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600' }}>{name}</Text>
        <Text numberOfLines={1} style={{ fontSize: 13, color: colors.faint }}>{note}</Text>
      </View>
      {checked ? (
        <Icon name="check" size={20} color={colors.sky} weight="semibold" />
      ) : (
        <Text maxFontSizeMultiplier={1.1} style={{ fontFamily: ARABIC, fontSize: 19, lineHeight: 32, color: colors.sky }}>{arabic}</Text>
      )}
    </Pressable>
  );
}

/** The same in half of the width, with only its number and name. */
export function PlaceTile({ number, name, note, marked = false, onPress }: Omit<Props, 'arabic' | 'checked'>) {
  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={`${number}, ${name}, ${note}`}
      accessibilityState={{ selected: marked }}
      style={({ pressed }) => [look(marked, pressed), { flex: 1, gap: 7, minHeight: 46, paddingLeft: 6, paddingRight: 8 }]}>
      <StarNumber value={number} size={32} />
      <Text maxFontSizeMultiplier={1.15} numberOfLines={1} style={{ flex: 1, fontSize: 15, fontWeight: '600' }}>{name}</Text>
    </Pressable>
  );
}
