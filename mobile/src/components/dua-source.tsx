import { Linking, Pressable } from 'react-native';

import { Icon } from '@/components/icon';
import { Text } from '@/components/text';
import { linkOf, sourceOf, type Dua } from '@/duas/duas';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** The hadith or the verse, which opens on its page in the internet. */
export function DuaSource({ dua }: { dua: Dua }) {
  const texts = useTexts();
  return (
    <Pressable
      accessibilityRole="link"
      hitSlop={10}
      onPress={() => void Linking.openURL(linkOf(dua))}
      style={({ pressed }) => ({ flexDirection: 'row', alignItems: 'center', gap: 7, flexShrink: 1, opacity: pressed ? 0.5 : 1 })}>
      <Icon name="book" size={16} color={colors.sky} />
      <Text numberOfLines={1} style={{ flexShrink: 1, fontSize: 14, fontWeight: '500', color: colors.sky }}>{sourceOf(dua, texts)}</Text>
    </Pressable>
  );
}
