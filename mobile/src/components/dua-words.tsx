import { View } from 'react-native';

import { Text } from '@/components/text';
import type { Dua } from '@/duas/duas';
import { useReader } from '@/quran/reader-settings';
import { useTexts } from '@/texts';
import { colors, MUSHAF } from '@/theme';

/** The words of a dua, how they are read and what they mean, as big as the texts of the Quran. */
export function DuaWords({ dua, centered = false }: { dua: Dua; centered?: boolean }) {
  const { say } = useTexts();
  const { arabicSize, transliteration, transliterationSize, transliterationBold, translationSize, translationBold } = useReader();
  // Long ones would be endless in the size of a single verse.
  const size = Math.round(arabicSize * (dua.arabic.length > 260 ? 0.7 : 0.85));
  const align = centered ? ('center' as const) : undefined;
  return (
    <View style={{ gap: 12 }}>
      <Text
        maxFontSizeMultiplier={1}
        accessibilityLanguage="ar"
        style={{ fontFamily: MUSHAF, fontSize: size, lineHeight: Math.round(size * 2.1), writingDirection: 'rtl', textAlign: centered ? 'center' : 'right', color: '#FFFFFF' }}>
        {dua.arabic}
      </Text>
      {transliteration && (
        <Text style={{ fontSize: transliterationSize - 1, lineHeight: Math.round((transliterationSize - 1) * 1.45), fontWeight: transliterationBold ? '600' : '400', textAlign: align, color: colors.sky }}>{dua.transliteration}</Text>
      )}
      <Text style={{ fontSize: translationSize - 1, lineHeight: Math.round((translationSize - 1) * 1.45), fontWeight: translationBold ? '600' : '400', textAlign: align }}>{say(dua.meaning, dua.meaningEnglish)}</Text>
    </View>
  );
}
