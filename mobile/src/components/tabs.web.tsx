import { TabList, Tabs, TabSlot, TabTrigger } from 'expo-router/ui';

import { FloatingPlayer } from '@/components/mini-player';
import { Text } from '@/components/text';
import { colors } from '@/theme';

const TABS = [
  ['(ballina)', '/', 'Ballina'],
  ['extra', '/extra', 'Extra'],
  ['kurani', '/kurani', 'Kurani'],
  ['duate', '/duate', 'Duatë'],
  ['cilesimet', '/cilesimet', 'Cilësimet'],
] as const;

/** A plain bar of the same height as the iPhone's, only for checking the layout in a browser. */
export function AppTabs() {
  return (
    <Tabs style={{ flex: 1 }}>
      <TabSlot style={{ flex: 1 }} />
      <FloatingPlayer />
      <TabList style={{ height: 83, paddingBottom: 34, alignItems: 'center', justifyContent: 'space-around', backgroundColor: colors.panel }}>
        {TABS.map(([name, href, label]) => (
          <TabTrigger key={name} name={name} href={href}>
            <Text style={{ fontSize: 12, color: colors.sky }}>{label}</Text>
          </TabTrigger>
        ))}
      </TabList>
    </Tabs>
  );
}
