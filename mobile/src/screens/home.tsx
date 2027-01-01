import { useWindowDimensions, View } from 'react-native';

import { around, clock, dateLabel, extrasFor, prayersFor, type Prayer } from '@shared/prayer';

import { CityMenu } from '@/components/city-menu';
import { Countdown } from '@/components/countdown';
import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { SunPath } from '@/components/sun-path';
import { Text } from '@/components/text';
import { useNow } from '@/hooks/use-now';
import { useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

export function Home() {
  const now = useNow('minute');
  const settings = useSettings();
  const { city } = settings;
  const { say } = useTexts();
  const { width } = useWindowDimensions();
  const today = prayersFor(now, city, 0, settings);
  const { current, next } = around(now, city, settings);
  const tomorrow = next.at > today[4].at;
  const sunrise = extrasFor(now, city)[0].from;

  return (
    <>
      <CityMenu />
      <Screen fill>
        <View
          style={{
            flexGrow: 1,
            padding: 20,
            gap: 8,
            borderRadius: 28,
            borderCurve: 'continuous',
            borderWidth: 1,
            borderColor: colors.line,
            backgroundColor: colors.panel,
            overflow: 'hidden',
          }}>
          <View>
            <Text style={{ fontSize: 15, color: colors.muted }}>{dateLabel(now, settings)}</Text>
            <View style={{ flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', flexWrap: 'wrap', columnGap: 12 }}>
              <Text accessibilityRole="header" style={{ fontSize: 38, fontWeight: '700', letterSpacing: -0.5 }}>{next.name}</Text>
              <Text style={{ fontSize: 17, color: colors.sky, fontVariant: ['tabular-nums'] }}>
                {tomorrow ? say('nesër në ', 'tomorrow at ') : say('sot në ', 'today at ')}{clock(next.at)}
              </Text>
            </View>
          </View>
          <TimeLeft until={next.at} width={width - 74} />
          <View style={{ flexGrow: 1, minHeight: 90, maxHeight: 220, marginTop: 6 }}>
            <SunPath now={Math.floor(now / 60_000) * 60_000} prayers={today} sunrise={sunrise} />
          </View>
        </View>

        <View style={{ gap: 7 }}>
          {today.map((prayer) => {
            // After midnight it is still the time of last evening's jacia.
            const isNow = prayer.id === current?.id;
            return <PrayerRow key={prayer.id} prayer={isNow ? current : prayer} isNow={isNow} passed={prayer.at <= now} />;
          })}
        </View>
      </Screen>
    </>
  );
}

/** On its own, so that the page and the way of the sun are not drawn again every second. */
function TimeLeft({ until, width }: { until: number; width: number }) {
  const now = useNow();
  return <Countdown left={until - now} width={width} />;
}

function PrayerRow({ prayer, isNow, passed }: { prayer: Prayer; isNow: boolean; passed: boolean }) {
  const { say } = useTexts();
  return (
    <View
      accessible
      accessibilityLabel={`${prayer.name}, ${clock(prayer.at)}${isNow ? say(', koha e tanishme', ', the current time') : ''}`}
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 14,
        paddingHorizontal: 16,
        minHeight: 48,
        borderRadius: 18,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: isNow ? colors.accent : colors.line,
        backgroundColor: isNow ? colors.accent : colors.panel,
      }}>
      <Icon name={prayer.id} color={isNow ? '#FFFFFF' : passed ? colors.faint : colors.sky} />
      <Text style={{ flex: 1, fontSize: 17, fontWeight: '500', color: isNow ? '#FFFFFF' : colors.muted }}>{prayer.name}</Text>
      <Text style={{ fontSize: 22, fontWeight: '600', color: isNow ? '#FFFFFF' : passed ? colors.faint : colors.ink, fontVariant: ['tabular-nums'] }}>
        {clock(prayer.at)}
      </Text>
    </View>
  );
}
