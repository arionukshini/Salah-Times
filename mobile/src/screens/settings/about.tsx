import Constants from 'expo-constants';
import { Image } from 'expo-image';
import { Fragment } from 'react';
import { Linking, Pressable, View } from 'react-native';

import { Screen } from '@/components/screen';
import { Card, Line } from '@/components/settings';
import { Text } from '@/components/text';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

const SOURCES = [
  { albanian: 'Kohët e namazit', english: 'Prayer times', name: 'Takvimi 2026' },
  { albanian: 'Teksti i Kuranit', english: 'Text of the Quran', name: 'Tanzil Project', link: 'https://tanzil.net' },
  { albanian: 'Përkthimet dhe zëri i ajeteve', english: 'Translations and audio of the verses', name: 'Quran.com', link: 'https://quran.com' },
  { albanian: 'Duatë', english: 'Duas', name: 'Sahih al-Bukhari, Sahih Muslim', link: 'https://sunnah.com' },
  { albanian: 'Kodi i aplikacionit', english: 'Code of the app', name: 'GitHub', link: 'https://github.com/arionukshini/Salah-Times' },
];

/** The version, and where everything in the app comes from. */
export function AboutPart() {
  const { say } = useTexts();
  return (
    <Screen>
      <View style={{ alignItems: 'center', gap: 10, paddingVertical: 18 }}>
        <Image source={require('../../../assets/icon.png')} accessible={false} style={{ width: 84, height: 84, borderRadius: 20, borderCurve: 'continuous' }} />
        <View style={{ alignItems: 'center' }}>
          <Text style={{ fontSize: 21, fontWeight: '700' }}>Salah Times</Text>
          <Text style={{ fontSize: 15, color: colors.faint }}>{say('Versioni', 'Version')} {Constants.expoConfig?.version}</Text>
        </View>
      </View>
      <Card title={say('Burimet', 'Sources')}>
        {SOURCES.map(({ albanian, english, name, link }, index) => (
          <Fragment key={english}>
            {index > 0 && <Line />}
            <Pressable
              disabled={!link}
              accessibilityRole={link ? 'link' : 'text'}
              onPress={() => link && void Linking.openURL(link)}
              style={({ pressed }) => ({ gap: 1, paddingHorizontal: 16, paddingVertical: 11, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
              <Text style={{ fontSize: 14, color: colors.faint }}>{say(albanian, english)}</Text>
              <Text style={{ fontSize: 16, fontWeight: '500', color: link ? colors.sky : colors.ink }}>{name}</Text>
            </Pressable>
          </Fragment>
        ))}
      </Card>
    </Screen>
  );
}
