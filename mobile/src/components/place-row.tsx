import { View } from 'react-native';

import { Icon } from '@/components/icon';
import { Press } from '@/components/press';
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

/** A surah, a juz or a verse in a list. */
export function PlaceRow({ number, name, note, arabic, marked = false, checked = false, onPress }: Props) {
  return (
    <Press
      onPress={onPress}
      accessibilityLabel={`${number}, ${name}, ${note}`}
      accessibilityState={{ selected: marked || checked }}
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 12,
        paddingLeft: 10,
        paddingRight: 16,
        minHeight: 64,
        borderRadius: 18,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: marked || checked ? colors.accent : colors.line,
        backgroundColor: marked || checked ? colors.accentSoft : colors.panel,
      }}>
      <StarNumber value={number} />
      <View style={{ flex: 1 }}>
        <Text numberOfLines={1} style={{ fontSize: 16, fontWeight: '600' }}>{name}</Text>
        <Text numberOfLines={1} style={{ fontSize: 14, color: colors.faint }}>{note}</Text>
      </View>
      {checked ? (
        <Icon name="check" size={20} color={colors.sky} weight="semibold" />
      ) : (
        <Text maxFontSizeMultiplier={1.1} style={{ fontFamily: ARABIC, fontSize: 21, lineHeight: 36, color: colors.sky }}>{arabic}</Text>
      )}
    </Press>
  );
}
