import { Stack } from 'expo-router';

/** A word in the header, with the system's own button. */
export function HeaderButton({ label, onPress }: { label: string; onPress: () => void }) {
  return (
    <Stack.Toolbar placement="right">
      <Stack.Toolbar.Button variant="done" onPress={onPress}>
        {label}
      </Stack.Toolbar.Button>
    </Stack.Toolbar>
  );
}
