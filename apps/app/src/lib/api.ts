import { createNosuApiClient } from '@nosu/api-client';
import { useSessionStore } from '../stores/useSessionStore';

const apiBaseUrl = process.env.EXPO_PUBLIC_API_URL ?? 'http://localhost:5000';

export const apiClient = createNosuApiClient({
  baseUrl: apiBaseUrl,
  getAccessToken: () => useSessionStore.getState().accessToken,
});
