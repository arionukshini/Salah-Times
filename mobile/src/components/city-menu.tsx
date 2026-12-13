import { Stack } from 'expo-router';

import { CITIES } from '@shared/prayer';

import { saveSettings, useSettings } from '@/hooks/use-settings';

/** The city button in the header, with the system's own menu. */
export function CityMenu() {
  const { city } = useSettings();
  return (
    <Stack.Toolbar placement="right">
      <Stack.Toolbar.Menu title="Qyteti" accessibilityLabel={`Qyteti: ${city}`}>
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
