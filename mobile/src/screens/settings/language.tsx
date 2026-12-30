import { Fragment } from 'react';

import { Screen } from '@/components/screen';
import { Card, ChoiceRow, Line } from '@/components/settings';
import { LANGUAGES, saveSettings, useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';

/** One language for the whole app. */
export function LanguagePart() {
  const settings = useSettings();
  const { say } = useTexts();
  return (
    <Screen>
      <Card note={say('Emrat e sureve dhe të recituesve janë gjithmonë në anglisht.', 'The names of the surahs and the reciters are always in English.')}>
        {LANGUAGES.map(({ name, prayers, englishText, englishPrayers }, index) => (
          <Fragment key={prayers + name}>
            {index > 0 && <Line />}
            <ChoiceRow
              title={name}
              note={prayers}
              chosen={settings.englishText === englishText && settings.englishPrayers === englishPrayers}
              onPress={() => saveSettings({ englishText, englishPrayers })}
            />
          </Fragment>
        ))}
      </Card>
    </Screen>
  );
}
