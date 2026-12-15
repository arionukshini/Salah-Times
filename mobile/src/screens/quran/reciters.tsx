import { Stack, useLocalSearchParams, useRouter } from 'expo-router';
import { useWindowDimensions, View } from 'react-native';

import { RECITERS, type Reciter } from '@shared/reciters';
import surahs from '@shared/data/surahs.json';

import { Press } from '@/components/press';
import { Screen } from '@/components/screen';
import { StarArt } from '@/components/star-art';
import { Text } from '@/components/text';
import { useTexts } from '@/texts';
import { ARABIC, colors } from '@/theme';

const GAP = 12;

/** All reciters. Opened from a surah it already knows what to recite. */
export function Reciters() {
  const router = useRouter();
  const { surah } = useLocalSearchParams<{ surah?: string }>();
  const { width } = useWindowDimensions();
  const { say, surah: surahName } = useTexts();
  const chosen = surahs.find((item) => String(item.number) === surah);

  const open = (reciter: Reciter) => {
    const params = { reciter: reciter.id, ...(chosen && { surah: String(chosen.number) }) };
    router.push({ pathname: chosen ? '/kurani/degjo' : '/kurani/suret', params });
  };

  return (
    <>
      <Stack.Screen options={{ title: chosen ? surahName(chosen) : say('Sipas recituesit', 'By reciter') }} />
      <Screen>
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', columnGap: GAP, rowGap: 18 }}>
          {RECITERS.map((reciter, index) => (
            <ReciterCard key={reciter.id} reciter={reciter} seed={index + 2} width={Math.floor((width - 32 - GAP) / 2)} onPress={() => open(reciter)} />
          ))}
        </View>
      </Screen>
    </>
  );
}

function ReciterCard({ reciter, seed, width, onPress }: { reciter: Reciter; seed: number; width: number; onPress: () => void }) {
  const texts = useTexts();
  const name = texts.reciter(reciter);
  const country = texts.country(reciter);
  return (
    <Press onPress={onPress} accessibilityLabel={`${name}, ${country}`} style={{ width, gap: 8 }}>
      {(pressed) => (
        <>
          <View style={{ width, height: width, borderRadius: 24, borderCurve: 'continuous', overflow: 'hidden', alignItems: 'center', justifyContent: 'center', paddingHorizontal: 12 }}>
            <StarArt seed={seed} bright={pressed} />
            <Text maxFontSizeMultiplier={1} style={{ fontFamily: ARABIC, fontSize: 23, lineHeight: 40, textAlign: 'center', color: '#FFFFFF' }}>{reciter.arabic}</Text>
          </View>
          <View style={{ paddingHorizontal: 4 }}>
            <Text style={{ fontSize: 15, fontWeight: '600', color: pressed ? colors.sky : colors.ink }}>{name}</Text>
            <Text style={{ fontSize: 14, color: colors.faint }}>{country}</Text>
          </View>
        </>
      )}
    </Press>
  );
}
