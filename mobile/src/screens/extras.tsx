import { View } from 'react-native';

import { clock, extrasFor, nightFor, prayerName, type Extra } from '@shared/prayer';

import { CityMenu } from '@/components/city-menu';
import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Text } from '@/components/text';
import { useNow } from '@/hooks/use-now';
import { useSettings } from '@/hooks/use-settings';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

export function Extras() {
  const now = useNow('minute');
  const settings = useSettings();
  const { city } = settings;
  const extras = extrasFor(now, city, settings);
  const { akshami, sabahu } = nightFor(now, city);

  return (
    <>
      <CityMenu />
      <Screen>
        <View style={{ gap: 8 }}>
          {extras.slice(0, 2).map((extra) => (
            <ExtraRow key={extra.id} extra={extra} />
          ))}
        </View>

        <View style={{ padding: 16, gap: 16, borderRadius: 28, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.panel }}>
          <View style={{ gap: 10 }}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
              <NightEnd name={prayerName('akshami', settings)} at={akshami} />
              <NightEnd name={prayerName('sabahu', settings)} at={sabahu} />
            </View>
            <NightBar value={(now - akshami) / (sabahu - akshami)} />
          </View>
          <View style={{ gap: 8 }}>
            {extras.slice(2).map((extra) => (
              <ExtraRow key={extra.id} extra={extra} inside />
            ))}
          </View>
        </View>
      </Screen>
    </>
  );
}

function ExtraRow({ extra, inside = false }: { extra: Extra; inside?: boolean }) {
  const { say } = useTexts();
  return (
    <View
      accessible
      style={{
        flexDirection: 'row',
        alignItems: 'center',
        gap: 12,
        padding: 14,
        borderRadius: 20,
        borderCurve: 'continuous',
        borderWidth: 1,
        borderColor: colors.line,
        backgroundColor: inside ? colors.night : colors.panel,
      }}>
      <View style={{ width: 42, height: 42, borderRadius: 14, borderCurve: 'continuous', backgroundColor: colors.accentSoft, alignItems: 'center', justifyContent: 'center' }}>
        <Icon name={extra.id} color={colors.sky} />
      </View>
      <View style={{ flex: 1, gap: 1 }}>
        <Text style={{ fontSize: 16, fontWeight: '600' }}>{extra.name}</Text>
        <Text style={{ fontSize: 14, color: colors.faint }}>{extra.note}</Text>
      </View>
      <View style={{ alignItems: 'flex-end' }}>
        <Text style={{ fontSize: 20, fontWeight: '600', color: colors.sky, fontVariant: ['tabular-nums'] }}>{clock(extra.from)}</Text>
        {extra.to !== undefined && (
          <Text style={{ fontSize: 15, fontWeight: '500', color: colors.sky, fontVariant: ['tabular-nums'] }}>{say('deri', 'until')} {clock(extra.to)}</Text>
        )}
      </View>
    </View>
  );
}

function NightEnd({ name, at }: { name: string; at: number }) {
  return (
    <Text style={{ fontSize: 15, color: colors.muted }}>
      {name} <Text style={{ fontSize: 15, fontWeight: '600', fontVariant: ['tabular-nums'] }}>{clock(at)}</Text>
    </Text>
  );
}

/** The night in three thirds, filled up to now, with a mark in the middle. */
function NightBar({ value }: { value: number }) {
  return (
    <View style={{ height: 22, justifyContent: 'center' }}>
      <View style={{ flexDirection: 'row', gap: 3, height: 14, borderRadius: 7, overflow: 'hidden' }}>
        {[0, 1, 2].map((third) => (
          <View key={third} style={{ flex: 1, borderRadius: 3, overflow: 'hidden', backgroundColor: colors.accentSoft }}>
            <View style={{ height: '100%', width: `${Math.min(1, Math.max(0, value * 3 - third)) * 100}%`, backgroundColor: colors.accent }} />
          </View>
        ))}
      </View>
      <View style={{ position: 'absolute', left: '50%', marginLeft: -1.5, width: 3, height: 22, borderRadius: 1.5, backgroundColor: colors.sky }} />
    </View>
  );
}
