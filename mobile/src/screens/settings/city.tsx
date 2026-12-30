import { Fragment } from 'react';

import { CITIES, offsetText } from '@shared/prayer';

import { Screen } from '@/components/screen';
import { Card, ChoiceRow, Line } from '@/components/settings';
import { saveSettings, useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';

/** The prayer times of which city. */
export function CityPart() {
  const { city } = useSettings();
  const { say } = useTexts();
  return (
    <Screen>
      <Card note={say('Minuta ndaj orarit bazë të Takvimit.', 'Minutes compared to the base Takvimi timetable.')}>
        {CITIES.map(({ name, offset }, index) => (
          <Fragment key={name}>
            {index > 0 && <Line />}
            <ChoiceRow title={name} note={offsetText(offset)} chosen={name === city} onPress={() => saveSettings({ city: name })} />
          </Fragment>
        ))}
      </Card>
    </Screen>
  );
}
