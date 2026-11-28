import type { RefreshTokenStorage } from './tokenStorage.types';

/**
 * Na web (ADR-0006), o refresh token trafega exclusivamente via cookie httpOnly SameSite=Strict.
 * Nenhum token é persistido em localStorage ou sessionStorage.
 */
export const refreshTokenStorage: RefreshTokenStorage = {
  async getRefreshToken() {
    return null;
  },
  async setRefreshToken(_token: string) {
    // Gerenciado via cookie httpOnly pelo back-end.
  },
  async clearRefreshToken() {
    // Limpo pelo endpoint de logout da API.
  },
};
