import { Redirect, Slot } from 'expo-router';
import { AuthLoadingScreen } from '../../src/components/AuthLoadingScreen';
import { useSessionStore } from '../../src/stores/useSessionStore';

export default function AuthLayout() {
  const phase = useSessionStore((state) => state.phase);

  if (phase === 'initializing') {
    return <AuthLoadingScreen />;
  }

  if (phase === 'authenticated') {
    return <Redirect href="/" />;
  }

  return <Slot />;
}
