import * as SecureStore from 'expo-secure-store';
import type { RefreshTokenStorage } from './tokenStorage.types';

const REFRESH_TOKEN_KEY = 'nosu.refresh_token';

export const refreshTokenStorage: RefreshTokenStorage = {
  async getRefreshToken() {
    return SecureStore.getItemAsync(REFRESH_TOKEN_KEY);
  },
  async setRefreshToken(token: string) {
    await SecureStore.setItemAsync(REFRESH_TOKEN_KEY, token);
  },
  async clearRefreshToken() {
    await SecureStore.deleteItemAsync(REFRESH_TOKEN_KEY);
  },
};
