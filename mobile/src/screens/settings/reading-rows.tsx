import { router } from 'expo-router';

import { Card, Line, LinkRow } from '@/components/settings';
import { deviceSync } from '@/device-sync';
import { versesText } from '@/quran/labels';
import { useReader } from '@/quran/reader-settings';
import { chosenTranslations } from '@/quran/translations';
import { reciterOf } from '@/quran/voice';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** How the Quran is read. In the settings of the app and in the reader, each with its own pages. */
export function ReadingRows({ folder }: { folder: '/leximi' | '/cilesimet' }) {
  const { say } = useTexts();
  const settings = useReader();
  const synced = useStore(deviceSync, ({ code }) => code !== '');
  return (
    <Card title={say('Kurani', 'Quran')}>
      <LinkRow icon="book" color="#7C4DF0" title={say('Leximi', 'Reading')} value={versesText(settings.goal, say)} onPress={() => router.push(`${folder}/qellimi`)} />
      <Line inset={58} />
      <LinkRow icon="reciter" color="#E07A2C" title={say('Recituesi', 'Reciter')} value={reciterOf(settings.reciter).name} onPress={() => router.push(`${folder}/recituesi`)} />
      <Line inset={58} />
      <LinkRow
        icon="language"
        color="#1D82E8"
        title={say('Përkthimi', 'Translation')}
        value={chosenTranslations(settings).map(({ name }) => name).join(', ') || say('Pa përkthim', 'None')}
        onPress={() => router.push(`${folder}/perkthimi`)}
      />
      <Line inset={58} />
      <LinkRow icon="textSize" color="#149A6B" title={say('Madhësia e tekstit', 'Text size')} onPress={() => router.push(`${folder}/teksti`)} />
      {folder === '/cilesimet' && (
        <>
          <Line inset={58} />
          <LinkRow icon="sync" color={colors.accent} title={say('Sinkronizimi', 'Sync')} value={synced ? say('Ndezur', 'On') : say('Fikur', 'Off')} onPress={() => router.push('/cilesimet/sinkronizimi')} />
        </>
      )}
    </Card>
  );
}
