import { NativeTabs } from 'expo-router/native-tabs';

import { FLOATS, FloatingPlayer, MiniPlayer } from '@/components/mini-player';
import { player } from '@/recitations/player';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** The real iOS tab bar, with liquid glass on iOS 26 and later. */
export function AppTabs() {
  const { say } = useTexts();
  const listening = useStore(player, (now) => now.current !== null);
  return (
    <>
      <NativeTabs tintColor={colors.sky} minimizeBehavior="onScrollDown">
        {!FLOATS && listening && (
          <NativeTabs.BottomAccessory>
            <AccessoryPlayer />
          </NativeTabs.BottomAccessory>
        )}
        <NativeTabs.Trigger name="(ballina)">
          <NativeTabs.Trigger.Icon sf={{ default: 'house', selected: 'house.fill' }} />
          <NativeTabs.Trigger.Label>{say('Ballina', 'Home')}</NativeTabs.Trigger.Label>
        </NativeTabs.Trigger>
        <NativeTabs.Trigger name="extra">
          <NativeTabs.Trigger.Icon sf={{ default: 'moon.stars', selected: 'moon.stars.fill' }} />
          <NativeTabs.Trigger.Label>Extra</NativeTabs.Trigger.Label>
        </NativeTabs.Trigger>
        <NativeTabs.Trigger name="kurani">
          <NativeTabs.Trigger.Icon sf={{ default: 'book', selected: 'book.fill' }} />
          <NativeTabs.Trigger.Label>{say('Kurani', 'Quran')}</NativeTabs.Trigger.Label>
        </NativeTabs.Trigger>
        <NativeTabs.Trigger name="duate">
          <NativeTabs.Trigger.Icon sf={{ default: 'hands.sparkles', selected: 'hands.sparkles.fill' }} />
          <NativeTabs.Trigger.Label>{say('Duatë', 'Duas')}</NativeTabs.Trigger.Label>
        </NativeTabs.Trigger>
        <NativeTabs.Trigger name="cilesimet">
          <NativeTabs.Trigger.Icon sf={{ default: 'gearshape', selected: 'gearshape.fill' }} />
          <NativeTabs.Trigger.Label>{say('Cilësimet', 'Settings')}</NativeTabs.Trigger.Label>
        </NativeTabs.Trigger>
      </NativeTabs>
      <FloatingPlayer />
    </>
  );
}

/** Next to the tabs it is smaller, once they moved together while scrolling. */
function AccessoryPlayer() {
  return <MiniPlayer small={NativeTabs.BottomAccessory.usePlacement() === 'inline'} />;
}
