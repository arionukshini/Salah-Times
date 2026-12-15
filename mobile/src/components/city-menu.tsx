import { Stack } from 'expo-router';

import { CITIES } from '@shared/prayer';

import { saveSettings, useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';

/** The city button in the header, with the system's own menu. */
export function CityMenu() {
  const { city } = useSettings();
  const { say } = useTexts();
  const title = say('Qyteti', 'City');
  return (
    <Stack.Toolbar placement="right">
      <Stack.Toolbar.Menu title={title} accessibilityLabel={`${title}: ${city}`}>
        <Stack.Toolbar.Label>{city}</Stack.Toolbar.Label>
        {CITIES.map(({ name }) => (
          <Stack.Toolbar.MenuAction key={name} isOn={name === city} onPress={() => saveSettings({ city: name })}>
            {name}
          </Stack.Toolbar.MenuAction>
        ))}
      </Stack.Toolbar.Menu>
    </Stack.Toolbar>
  );
}
