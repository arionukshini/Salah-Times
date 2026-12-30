import { Fragment } from 'react';

import { Screen } from '@/components/screen';
import { Card, ChoiceRow, Line, SwitchRow } from '@/components/settings';
import { MOST_TRANSLATIONS, saveReader, useReader } from '@/quran/reader-settings';
import { TRANSLATIONS } from '@/quran/translations';
import { useTexts } from '@/texts';

/** What stands under a verse: how it is read, and up to two translations in their order. */
export function TranslationPart() {
  const { say } = useTexts();
  const { transliteration, translation, translations } = useReader();
  return (
    <Screen>
      <Card>
        <SwitchRow
          title={say('Shfaq transliterimin', 'Show the transliteration')}
          note={say('Si lexohet arabishtja, me shkronja latine. Edhe te duatë.', 'How the Arabic is read, in Latin letters. In the duas too.')}
          value={transliteration}
          onChange={(value) => saveReader({ transliteration: value })}
        />
        <Line />
        <SwitchRow title={say('Shfaq përkthimin', 'Show the translation')} value={translation} onChange={(value) => saveReader({ translation: value })} />
      </Card>
      <Card
        title={say('Zgjidh deri në dy përkthime', 'Choose up to two translations')}
        note={say('I pari del sipër. Shtype përsëri për ta hequr. Përkthimet vijnë nga Quran.com.', 'The first one is on top. Tap again to take it out. The translations come from Quran.com.')}>
        {TRANSLATIONS.map(({ id, name, language }, index) => {
          const place = translations.indexOf(id);
          return (
            <Fragment key={id}>
              {index > 0 && <Line />}
              <ChoiceRow
                role="checkbox"
                title={name}
                note={language}
                chosen={place >= 0}
                mark={String(place + 1)}
                disabled={place < 0 && translations.length >= MOST_TRANSLATIONS}
                onPress={() => saveReader({ translations: place >= 0 ? translations.filter((other) => other !== id) : [...translations, id] })}
              />
            </Fragment>
          );
        })}
      </Card>
    </Screen>
  );
}
