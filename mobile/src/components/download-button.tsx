import * as Haptics from 'expo-haptics';
import { Pressable } from 'react-native';

import { Icon } from '@/components/icon';
import { Ring } from '@/components/ring';
import { choose } from '@/choose';
import { deleteDownload, download, stopDownload, useDownload } from '@/recitations/downloads';
import type { Recitation } from '@/recitations/list';
import { useTexts } from '@/texts';
import { colors } from '@/theme';

/** Downloads a recitation, stops that, or deletes it from the phone. */
export function DownloadButton({ item, color = colors.faint }: { item: Recitation; color?: string }) {
  const file = useDownload(item);
  const { say, recitation } = useTexts();
  const label = !file
    ? say('Shkarko', 'Download')
    : file.state === 'saved'
      ? say('E shkarkuar', 'Downloaded')
      : say('Ndalo shkarkimin', 'Stop the download');

  const press = () => {
    void Haptics.selectionAsync();
    if (!file) download([item]);
    else if (file.state !== 'saved') stopDownload([item]);
    else choose([{ label: say('Fshije nga telefoni', 'Delete from the phone'), danger: true, onPress: () => deleteDownload([item]) }], recitation(item).full);
  };

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      accessibilityValue={file?.state === 'loading' ? { min: 0, max: 100, now: Math.round(file.progress * 100) } : undefined}
      onPress={press}
      style={({ pressed }) => ({ width: 44, height: 44, alignItems: 'center', justifyContent: 'center', opacity: pressed ? 0.5 : 1 })}>
      {!file ? (
        <Icon name="download" size={24} color={color} />
      ) : file.state === 'saved' ? (
        <Icon name="saved" size={22} color={colors.sky} />
      ) : (
        <Ring value={file.progress} size={24} />
      )}
    </Pressable>
  );
}
