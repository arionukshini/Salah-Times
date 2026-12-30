import { useRouter } from 'expo-router';
import { View } from 'react-native';

import { RECITERS } from '@shared/reciters';
import surahs from '@shared/data/surahs.json';

import { Icon, type IconName } from '@/components/icon';
import { Press } from '@/components/press';
import { Screen } from '@/components/screen';
import { StarArt } from '@/components/star-art';
import { Text } from '@/components/text';
import { useTexts } from '@/texts';
import { ARABIC, colors } from '@/theme';

/** The recitations to listen to, chosen in one of three ways. */
export function Audio() {
  const router = useRouter();
  const { say } = useTexts();
  return (
    <Screen>
      <Section
        title={say('Recitimet', 'Recitations')}
        note={say('Të zgjedhura, edhe pa internet', 'Hand-picked, also without internet')}
        arabic="التلاوات"
        icon="headphones"
        seed={3}
        onPress={() => router.push('/kurani/recitimet')}
      />
      <Section
        title={say('Sipas sures', 'By surah')}
        note={`${surahs.length} ${say('sure', 'surahs')}`}
        arabic="السور"
        icon="book"
        seed={1}
        onPress={() => router.push('/kurani/suret')}
      />
      <Section
        title={say('Sipas recituesit', 'By reciter')}
        note={`${RECITERS.length} ${say('recitues', 'reciters')}`}
        arabic="القراء"
        icon="voice"
        seed={5}
        onPress={() => router.push('/kurani/recituesit')}
      />
    </Screen>
  );
}

type SectionProps = { title: string; note: string; arabic: string; icon: IconName; seed: number; onPress: () => void };

function Section({ title, note, arabic, icon, seed, onPress }: SectionProps) {
  return (
    <Press
      onPress={onPress}
      accessibilityLabel={`${title}, ${note}`}
      style={{ minHeight: 180, padding: 22, borderRadius: 28, borderCurve: 'continuous', overflow: 'hidden', justifyContent: 'space-between' }}>
      {(pressed) => (
        <>
          <StarArt seed={seed} bright={pressed} />
          <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
            <View style={{ width: 50, height: 50, borderRadius: 16, borderCurve: 'continuous', backgroundColor: 'rgba(255, 255, 255, 0.1)', alignItems: 'center', justifyContent: 'center' }}>
              <Icon name={icon} size={24} color="#FFFFFF" />
            </View>
            <View style={{ width: 44, height: 44, borderRadius: 22, borderWidth: 1, borderColor: 'rgba(255, 255, 255, 0.25)', backgroundColor: pressed ? '#FFFFFF' : 'transparent', alignItems: 'center', justifyContent: 'center' }}>
              <Icon name="arrow" size={18} color={pressed ? colors.accent : '#FFFFFF'} weight="medium" />
            </View>
          </View>
          <View style={{ flexDirection: 'row', alignItems: 'flex-end', justifyContent: 'space-between', gap: 8 }}>
            <View style={{ flexShrink: 1 }}>
              <Text style={{ fontSize: 26, fontWeight: '700', color: '#FFFFFF' }}>{title}</Text>
              <Text style={{ fontSize: 16, color: pressed ? '#FFFFFF' : colors.sky }}>{note}</Text>
            </View>
            <Text maxFontSizeMultiplier={1} style={{ fontFamily: ARABIC, fontSize: 36, lineHeight: 56, color: '#FFFFFF', opacity: pressed ? 1 : 0.35 }}>
              {arabic}
            </Text>
          </View>
        </>
      )}
    </Press>
  );
}
