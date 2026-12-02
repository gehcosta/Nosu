import { Redirect, Slot } from 'expo-router';
import { AuthLoadingScreen } from '../../src/components/AuthLoadingScreen';
import { useSessionStore } from '../../src/stores/useSessionStore';

export default function AuthenticatedAppLayout() {
  const phase = useSessionStore((state) => state.phase);

  if (phase === 'initializing') {
    return <AuthLoadingScreen />;
  }

  if (phase === 'unauthenticated') {
    return <Redirect href="/sign-in" />;
  }

  return <Slot />;
}
