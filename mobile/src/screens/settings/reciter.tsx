import { Fragment, useEffect } from 'react';
import { Pressable, View } from 'react-native';

import { Icon } from '@/components/icon';
import { Screen } from '@/components/screen';
import { Card, ChoiceRow, Line } from '@/components/settings';
import { Slider } from '@/components/slider';
import { Text } from '@/components/text';
import { saveReader, useReader } from '@/quran/reader-settings';
import { followSettings, hush, reciterOf, sample, sampleOf, VERSE_RECITERS, voice } from '@/quran/voice';
import { useStore } from '@/store';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** Whose voice reads the verses, and how fast. */
export function ReciterPart() {
  const { say } = useTexts();
  const { reciter, speed } = useReader();
  const { id, playing } = useStore(voice, (value) => value);

  useEffect(() => hush, []);

  return (
    <Screen>
      <Card>
        <View style={{ paddingHorizontal: 16, paddingTop: 14, paddingBottom: 8 }}>
          <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
            <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Shpejtësia e zërit', 'Speed of the voice')}</Text>
            <Text style={{ fontSize: 16, fontWeight: '600', color: colors.sky, fontVariant: ['tabular-nums'] }}>{speed}×</Text>
          </View>
          <Slider
            value={speed}
            min={0.5}
            max={2}
            step={0.25}
            name={say('Shpejtësia e zërit', 'Speed of the voice')}
            text={`${speed}×`}
            onChange={(value) => {
              saveReader({ speed: value });
              followSettings(false);
            }}
          />
        </View>
      </Card>
      <Card title={say('Zgjidh recituesin', 'Choose a reciter')} note={say('Me altoparlantin dëgjon si tingëllon.', 'The speaker lets you hear how he sounds.')}>
        {VERSE_RECITERS.map((item, index) => {
          const heard = playing && id === sampleOf(item);
          return (
            <Fragment key={item.number}>
              {index > 0 && <Line />}
              <ChoiceRow title={item.name} chosen={item === reciterOf(reciter)} onPress={() => saveReader({ reciter: item.number })}>
                <Pressable
                  accessibilityRole="button"
                  accessibilityLabel={`${heard ? say('Ndalo', 'Stop') : say('Dëgjo', 'Listen')}: ${item.name}`}
                  onPress={() => (heard ? hush() : sample(item))}
                  style={({ pressed }) => ({ width: 54, height: 52, alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.5 : 1 })}>
                  <Icon name={heard ? 'pause' : 'speaker'} size={19} color={colors.sky} />
                </Pressable>
              </ChoiceRow>
            </Fragment>
          );
        })}
      </Card>
    </Screen>
  );
}
