import Constants from 'expo-constants';
import { router } from 'expo-router';

import { DEFAULT_CITY } from '@shared/prayer';

import { Screen } from '@/components/screen';
import { Card, Line, LinkRow } from '@/components/settings';
import { useSettings, wantsTimes } from '@/hooks/use-settings';
import { useSaved } from '@/recitations/downloads';
import { ReadingRows } from '@/screens/settings/reading-rows';
import { size, useTexts } from '@/texts';

/** Everything there is to choose, each on its own page. */
export function SettingsScreen() {
  const { say } = useTexts();
  const settings = useSettings();
  const { city, englishText } = settings;
  const { bytes } = useSaved();
  return (
    <Screen>
      <Card title={say('Namazi', 'Prayer')}>
        <LinkRow icon="bell" color="#E03E52" title={say('Njoftimet', 'Notifications')} value={wantsTimes(settings) ? say('Ndezur', 'On') : say('Fikur', 'Off')} onPress={() => router.push('/cilesimet/njoftimet')} />
        <Line inset={58} />
        <LinkRow icon="pin" color="#12908E" title={say('Qyteti', 'City')} value={city === DEFAULT_CITY ? 'Takvimi' : city} onPress={() => router.push('/cilesimet/qyteti')} />
      </Card>
      <ReadingRows folder="/cilesimet" />
      <Card title={say('Aplikacioni', 'The app')}>
        <LinkRow icon="globe" color="#8A4FD8" title={say('Gjuha', 'Language')} value={englishText ? 'English' : 'Shqip'} onPress={() => router.push('/cilesimet/gjuha')} />
        <Line inset={58} />
        <LinkRow icon="storage" color="#3B6FD6" title={say('Shkarkimet', 'Downloads')} value={bytes > 0 ? size(bytes) : ''} onPress={() => router.push('/cilesimet/shkarkimet')} />
        <Line inset={58} />
        <LinkRow icon="info" color="#2F865A" title={say('Rreth aplikacionit', 'About the app')} value={Constants.expoConfig?.version} onPress={() => router.push('/cilesimet/rreth')} />
      </Card>
    </Screen>
  );
}
