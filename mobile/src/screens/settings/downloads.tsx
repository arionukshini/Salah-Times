import { View } from 'react-native';

import { choose } from '@/choose';
import { BigButton } from '@/components/big-button';
import { Screen } from '@/components/screen';
import { Card } from '@/components/settings';
import { Text } from '@/components/text';
import { deleteAll, useSaved } from '@/recitations/downloads';
import { size, useTexts } from '@/texts';
import { colors } from '@/theme';

/** The downloaded recitations, and a way to get the space back. */
export function DownloadsPart() {
  const { say } = useTexts();
  const { count, bytes } = useSaved();
  const text = `${count === 1 ? say('1 recitim', '1 recitation') : `${count} ${say('recitime', 'recitations')}`}, ${size(bytes)}`;
  const ask = () => choose([{ label: say('Fshiji të gjitha', 'Delete all'), danger: true, onPress: deleteAll }], `${say('Të shkarkuara', 'Downloaded')}: ${text}`);
  return (
    <Screen>
      <Card>
        <View style={{ gap: 1, padding: 16 }}>
          <Text style={{ fontSize: 16, fontWeight: '500' }}>{say('Recitimet', 'Recitations')}</Text>
          <Text style={{ fontSize: 14, color: colors.faint }}>
            {count === 0
              ? say('Ende asnjë. Shkarkoji te Kurani, Dëgjo recitime, për t’i dëgjuar edhe pa internet.', 'None yet. Download them in Quran, Listen to recitations, to hear them without internet too.')
              : `${text}. ${say('Luhen edhe pa internet.', 'They play without internet too.')}`}
          </Text>
        </View>
      </Card>
      {count > 0 && <BigButton quiet label={say('Fshiji të gjitha', 'Delete all')} onPress={ask} />}
    </Screen>
  );
}
