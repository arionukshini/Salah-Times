import * as Haptics from 'expo-haptics';
import { useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Pressable, Share, TextInput, View } from 'react-native';

import { clock, kosovoDate } from '@shared/prayer';

import { choose } from '@/choose';
import { BigButton } from '@/components/big-button';
import { Screen } from '@/components/screen';
import { Card, Line } from '@/components/settings';
import { Text } from '@/components/text';
import { codeText, deleteEverywhere, deviceSync, join, readCode, refreshSync, syncNow, turnOff, turnOn } from '@/device-sync';
import { useStore } from '@/store';
import { texts, useTexts } from '@/texts';
import { colors } from '@/theme';

const CODE = { fontFamily: 'Menlo', fontVariant: ['tabular-nums' as const] };
const note = { fontSize: 14, color: colors.faint };

/** Connects the phone with the other devices. The link of a QR code comes here with its code. */
export function SyncPart() {
  const { code: linked, at } = useLocalSearchParams<{ code?: string; at?: string }>();
  const on = useStore(deviceSync, ({ code, joining }) => code !== '' && !joining);
  const joined = useStore(deviceSync, (value) => value.joined);

  // Each link has its own time, so the same code can also be scanned again.
  useEffect(() => {
    if (linked) openLink(linked);
  }, [linked, at]);
  useEffect(() => {
    if (joined !== '') void Haptics.notificationAsync(joined === 'done' ? Haptics.NotificationFeedbackType.Success : Haptics.NotificationFeedbackType.Error);
  }, [joined]);
  useEffect(refreshSync, []);

  return <Screen>{on ? <Connected fresh={joined === 'done'} /> : <NotConnected />}</Screen>;
}

function openLink(linked: string) {
  const { say } = texts();
  const { code } = deviceSync.get();
  if (code === '') void join(linked);
  else if (code === readCode(linked)) syncNow();
  else {
    // Whoever sends such a link could otherwise take the phone away from the code of the user.
    const title = say('Ky telefon është i lidhur me një kod tjetër.', 'This phone is connected with another code.');
    choose([{ label: say('Lidhe me kodin e ri', 'Connect with the new code'), onPress: () => void join(linked) }], title);
  }
}

function NotConnected() {
  const { say } = useTexts();
  const { deleted, joining: busy, joined: result } = useStore(deviceSync, (value) => value);
  const [typed, setTyped] = useState('');
  const problem =
    result === 'wrong'
      ? say('Kodi ka 20 shenja, si në pajisjen tjetër.', 'The code has 20 characters, as on your other device.')
      : result === 'offline'
        ? say('Nuk ka internet. Provo përsëri.', 'There is no internet. Try again.')
        : result === 'unknown'
          ? say('Ky kod nuk u gjet.', 'This code was not found.')
          : result === 'refused'
            ? say('Nuk u lidh. Provo përsëri.', 'It could not connect. Try again.')
            : deleted
              ? say('Kodi i mëparshëm u fshi nga një pajisje tjetër.', 'The last code was deleted from another device.')
              : '';
  return (
    <>
      <Text style={{ fontSize: 16, color: colors.muted, paddingHorizontal: 4 }}>
        {say('Leximi i Kuranit dhe duatë e ditës bëhen të njëjta në telefon dhe në laptop.', 'Your Quran reading and daily duas become the same on your phone and your laptop.')}
      </Text>
      <Card title={say('E ke ndezur në laptop?', 'Is it on on your laptop?')}>
        <View style={{ padding: 16, gap: 12 }}>
          <Text style={{ fontSize: 15, color: colors.muted }}>
            {say('Skanoje kodin QR me kamerën e iPhone. E gjen në laptop te Cilësimet, Sinkronizimi. Ose shkruaje kodin këtu:', 'Scan the QR code with the camera of your iPhone. You find it on your laptop in Settings, Sync. Or type the code here:')}
          </Text>
          <TextInput
            value={typed}
            onChangeText={setTyped}
            onSubmitEditing={() => typed.trim() !== '' && void join(typed)}
            editable={!busy}
            accessibilityLabel={say('Kodi i pajisjes tjetër', 'Code of the other device')}
            placeholder="XXXXX-XXXXX-XXXXX-XXXXX"
            placeholderTextColor="#4C6680"
            autoCapitalize="characters"
            autoCorrect={false}
            autoComplete="off"
            spellCheck={false}
            returnKeyType="done"
            keyboardAppearance="dark"
            maxLength={40}
            style={[CODE, { height: 50, paddingHorizontal: 16, borderRadius: 16, borderCurve: 'continuous', borderWidth: 1, borderColor: colors.line, backgroundColor: colors.night, color: colors.ink, fontSize: 16 }]}
          />
          {problem !== '' && !busy && <Text accessibilityLiveRegion="polite" style={{ fontSize: 15, color: colors.sky }}>{problem}</Text>}
          <BigButton label={say('Lidhe', 'Connect')} busy={busy} disabled={typed.trim() === ''} onPress={() => void join(typed)} />
        </View>
      </Card>
      <Card
        title={say('Kjo është pajisja e parë?', 'Is this the first device?')}
        note={say('Pa llogari dhe pa emër. Në server ruhen vetëm këto, dhe mund ta fshish kur të duash.', 'No account and no name. Only this is on the server, and you can delete it at any time.')}>
        <View style={{ padding: 16 }}>
          <BigButton quiet label={say('Ndize me një kod të ri', 'Turn on with a new code')} disabled={busy} onPress={turnOn} />
        </View>
      </Card>
    </>
  );
}

function Connected({ fresh }: { fresh: boolean }) {
  const { say } = useTexts();
  const { code, state, last } = useStore(deviceSync, (value) => value);
  const [failed, setFailed] = useState(false);
  const status =
    state === 'working'
      ? say('Po sinkronizohet…', 'Syncing…')
      : state === 'offline'
        ? say('Nuk ka internet. Provohet përsëri vetë.', 'There is no internet. It tries again by itself.')
        : state === 'refused'
          ? say('Serveri nuk u përgjigj. Provohet përsëri vetë.', 'The server did not answer. It tries again by itself.')
          : last > 0
            ? say(`Për herë të fundit ${when(last)}.`, `Last time ${when(last)}.`)
            : '';

  const askDelete = () =>
    choose(
      [
        {
          label: say('Po, fshije', 'Yes, delete it'),
          danger: true,
          onPress: () => void deleteEverywhere().then((done) => setFailed(!done)),
        },
      ],
      say('Ndalet në të gjitha pajisjet. Çka ke lexuar mbetet në këtë telefon.', 'It ends on all devices. What you have read stays on this phone.'),
    );

  return (
    <>
      <Card>
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12, padding: 16 }}>
          <View style={{ flex: 1, gap: 2 }}>
            <Text style={{ fontSize: 17, fontWeight: '600' }}>{fresh ? say('Telefoni u lidh', 'Your phone is connected') : say('Sinkronizimi është i ndezur', 'Sync is on')}</Text>
            <Text accessibilityLiveRegion="polite" style={note}>{status}</Text>
          </View>
          <Link label={say('Tani', 'Now')} onPress={syncNow} />
        </View>
      </Card>
      <Card
        title={say('Lidhe një pajisje tjetër', 'Connect another device')}
        note={say('Kush e ka këtë kod, e sheh leximin dhe duatë e tua, prandaj mos ia trego askujt.', 'Whoever has this code sees your reading and your duas, so keep it to yourself.')}>
        <View style={{ padding: 16, gap: 12 }}>
          <Text style={{ fontSize: 15, color: colors.muted }}>{say('Shkruaje këtë kod te Sinkronizimi në pajisjen tjetër:', 'Type this code in Sync on the other device:')}</Text>
          <Text selectable maxFontSizeMultiplier={1} adjustsFontSizeToFit numberOfLines={1} style={[CODE, { fontSize: 19, fontWeight: '600', textAlign: 'center' }]}>{codeText(code)}</Text>
          <BigButton quiet label={say('Dërgoje ose kopjoje', 'Send or copy it')} onPress={() => void Share.share({ message: codeText(code) }).catch(() => {})} />
        </View>
      </Card>
      <Card>
        <Action title={say('Ndale në këtë telefon', 'Stop on this phone')} text={say('Pajisjet e tjera vazhdojnë me të njëjtin kod.', 'The other devices go on with the same code.')} onPress={turnOff} />
        <Line />
        <Action
          title={say('Fshije nga serveri', 'Delete it from the server')}
          text={failed ? say('Nuk u fshi. Provo përsëri.', 'It was not deleted. Try again.') : say('Ndalet në të gjitha pajisjet.', 'It ends on all devices.')}
          danger
          onPress={askDelete}
        />
      </Card>
    </>
  );
}

function Link({ label, onPress }: { label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" hitSlop={12} onPress={onPress} style={({ pressed }) => ({ opacity: pressed ? 0.5 : 1 })}>
      <Text style={{ fontSize: 16, fontWeight: '600', color: colors.sky }}>{label}</Text>
    </Pressable>
  );
}

function Action({ title, text, danger = false, onPress }: { title: string; text: string; danger?: boolean; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" onPress={onPress} style={({ pressed }) => ({ gap: 1, paddingHorizontal: 16, paddingVertical: 12, backgroundColor: pressed ? colors.accentSoft : 'transparent' })}>
      <Text style={{ fontSize: 16, fontWeight: '500', color: danger ? '#FF7A7A' : colors.sky }}>{title}</Text>
      <Text style={note}>{text}</Text>
    </Pressable>
  );
}

/** "14:05", and with the day when it was not today. */
function when(at: number) {
  const day = (moment: number) => kosovoDate(moment).toISOString().slice(0, 10);
  const [, month, date] = day(at).split('-');
  return day(at) === day(Date.now()) ? clock(at) : `${date}.${month}, ${clock(at)}`;
}
