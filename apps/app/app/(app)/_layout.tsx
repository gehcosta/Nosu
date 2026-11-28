import { Slot } from 'expo-router';
import { AppShell } from '../../src/components/AppShell';

export default function AuthenticatedAppLayout() {
  return (
    <AppShell>
      <Slot />
    </AppShell>
  );
}
