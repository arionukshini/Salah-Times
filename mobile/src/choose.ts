import { ActionSheetIOS, Platform } from 'react-native';

import { texts } from '@/texts';

export type Choice = { label: string; onPress: () => void; danger?: boolean };

/** The list of choices that iOS slides up from below. */
export function choose(choices: Choice[], title?: string) {
  // The browser is only for checking the layout.
  if (Platform.OS !== 'ios') {
    const typed = Number(window.prompt(choices.map(({ label }, index) => `${index + 1} ${label}`).join('\n')));
    choices[typed - 1]?.onPress();
    return;
  }
  const danger = choices.findIndex((choice) => choice.danger);
  ActionSheetIOS.showActionSheetWithOptions(
    {
      title,
      options: [...choices.map(({ label }) => label), texts().say('Anulo', 'Cancel')],
      cancelButtonIndex: choices.length,
      destructiveButtonIndex: danger < 0 ? undefined : danger,
      userInterfaceStyle: 'dark',
    },
    (index) => choices[index]?.onPress(),
  );
}
