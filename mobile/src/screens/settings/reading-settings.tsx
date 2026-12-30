import { router } from 'expo-router';

import { HeaderButton } from '@/components/header-button';
import { Screen } from '@/components/screen';
import { ReadingRows } from '@/screens/settings/reading-rows';
import { useTexts } from '@/texts';

/** Only the parts about reading, opened from the reader. */
export function ReadingSettings() {
  const { say } = useTexts();
  return (
    <>
      <HeaderButton label={say('Gati', 'Done')} onPress={() => router.back()} />
      <Screen>
        <ReadingRows folder="/leximi" />
      </Screen>
    </>
  );
}
