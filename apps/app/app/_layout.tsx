import '../global.css';

import { useEffect } from 'react';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { QueryClientProvider } from '@tanstack/react-query';
import { I18nextProvider } from 'react-i18next';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { AuthLoadingScreen } from '../src/components/AuthLoadingScreen';
import { attachCrossTabSessionListener, bootstrapSession } from '../src/lib/auth/sessionManager';
import { i18n } from '../src/lib/i18n';
import { queryClient } from '../src/lib/queryClient';
import { useSessionStore } from '../src/stores/useSessionStore';

function RootNavigator() {
  const phase = useSessionStore((state) => state.phase);

  useEffect(() => {
    const unsubscribe = attachCrossTabSessionListener();
    void bootstrapSession();
    return unsubscribe;
  }, []);

  if (phase === 'initializing') {
    return <AuthLoadingScreen />;
  }

  return <Stack screenOptions={{ headerShown: false }} />;
}

export default function RootLayout() {
  return (
    <SafeAreaProvider>
      <I18nextProvider i18n={i18n}>
        <QueryClientProvider client={queryClient}>
          <StatusBar style="auto" />
          <RootNavigator />
        </QueryClientProvider>
      </I18nextProvider>
    </SafeAreaProvider>
  );
}
