import { useLocalSearchParams } from 'expo-router';
import { View } from 'react-native';

import { RECITERS } from '@shared/reciters';
import surahs from '@shared/data/surahs.json';

import { Icon } from '@/components/icon';
import { StarArt } from '@/components/star-art';
import { Text } from '@/components/text';
import { useTexts } from '@/texts';
import { ARABIC, colors } from '@/theme';

/** The sheet for one surah by one reciter. The play button comes with the recordings. */
export function Listen() {
  const params = useLocalSearchParams<{ surah: string; reciter: string }>();
  const surah = surahs.find((item) => String(item.number) === params.surah) ?? surahs[0];
  const texts = useTexts();
  const index = Math.max(0, RECITERS.findIndex((item) => item.id === params.reciter));

  return (
    <View style={{ padding: 24, paddingTop: 32, paddingBottom: 40, gap: 20, alignItems: 'center' }}>
      <View style={{ width: 200, height: 200, borderRadius: 32, borderCurve: 'continuous', overflow: 'hidden', alignItems: 'center', justifyContent: 'center' }}>
        <StarArt seed={index + 2} bright />
        <Text maxFontSizeMultiplier={1} style={{ fontFamily: ARABIC, fontSize: 38, lineHeight: 64, textAlign: 'center', color: '#FFFFFF' }}>{surah.arabic}</Text>
      </View>
      <View style={{ alignItems: 'center', gap: 2 }}>
        <Text accessibilityRole="header" style={{ fontSize: 24, fontWeight: '700', textAlign: 'center' }}>{texts.surah(surah)}</Text>
        <Text style={{ fontSize: 16, color: colors.muted, textAlign: 'center' }}>{texts.reciter(RECITERS[index])}</Text>
      </View>
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8, paddingHorizontal: 18, height: 44, borderRadius: 22, backgroundColor: colors.accentSoft }}>
        <Icon name="voice" size={18} color={colors.sky} />
        <Text style={{ fontSize: 16, fontWeight: '500', color: colors.sky }}>{texts.say('Audio së shpejti', 'Audio coming soon')}</Text>
      </View>
    </View>
  );
}
