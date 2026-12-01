import { create } from 'zustand';
import type { CurrentUserResponse, MenuItemResponse } from '@nosu/api-client';

export type SessionPhase = 'initializing' | 'authenticated' | 'unauthenticated';

export type SessionUser = {
  id: string;
  email: string;
  displayName: string;
  isEmailConfirmed?: boolean;
  createdAt?: string;
  roles: string[];
  permissions: string[];
};

export type SessionDiagnosticEventStatus = 'info' | 'success' | 'warning' | 'error';

export type SessionDiagnosticEvent = {
  id: string;
  timestampUtc: string;
  type: string;
  status: SessionDiagnosticEventStatus;
  detail: string;
};

export type SetSessionPayload = {
  accessToken: string;
  accessTokenExpiresAt?: string | null;
  user:
    | CurrentUserResponse
    | (Omit<SessionUser, 'roles' | 'permissions'> & {
        roles?: string[];
        permissions?: string[];
      });
  menus?: MenuItemResponse[];
};

export type SessionState = {
  phase: SessionPhase;
  accessToken: string | null;
  accessTokenExpiresAt: string | null;
  lastRefreshedAt: string | null;
  user: SessionUser | null;
  menus: MenuItemResponse[];
  activeHouseholdId: string | null;
  sessionEvents: SessionDiagnosticEvent[];
  setPhase: (phase: SessionPhase) => void;
  setTokens: (payload: {
    accessToken: string;
    accessTokenExpiresAt: string;
    refreshedAt?: string;
  }) => void;
  setIdentity: (payload: { user: CurrentUserResponse; menus: MenuItemResponse[] }) => void;
  setSession: (payload: SetSessionPayload) => void;
  setActiveHousehold: (householdId: string | null) => void;
  recordEvent: (event: Omit<SessionDiagnosticEvent, 'id' | 'timestampUtc'>) => void;
  clearSession: () => void;
};

const MAX_DIAGNOSTIC_EVENTS = 50;
let eventSequence = 0;

function normalizeUser(user: SetSessionPayload['user']): SessionUser {
  return {
    id: user.id,
    email: user.email,
    displayName: user.displayName,
    isEmailConfirmed: user.isEmailConfirmed,
    createdAt: user.createdAt,
    roles: [...(user.roles ?? [])],
    permissions: [...(user.permissions ?? [])],
  };
}

/**
 * Sessão mantida exclusivamente em memória (ADR-0006 / ADR-0010):
 * nenhum access token, refresh token ou credencial é gravado em localStorage/sessionStorage.
 */
export const useSessionStore = create<SessionState>((set) => ({
  phase: 'initializing',
  accessToken: null,
  accessTokenExpiresAt: null,
  lastRefreshedAt: null,
  user: null,
  menus: [],
  activeHouseholdId: null,
  sessionEvents: [],

  setPhase: (phase) => set({ phase }),

  setTokens: ({ accessToken, accessTokenExpiresAt, refreshedAt }) =>
    set({
      accessToken,
      accessTokenExpiresAt,
      lastRefreshedAt: refreshedAt ?? new Date().toISOString(),
    }),

  setIdentity: ({ user, menus }) =>
    set({
      phase: 'authenticated',
      user: normalizeUser(user),
      menus,
    }),

  setSession: ({ accessToken, accessTokenExpiresAt, user, menus }) =>
    set((state) => ({
      phase: 'authenticated',
      accessToken,
      accessTokenExpiresAt: accessTokenExpiresAt ?? state.accessTokenExpiresAt,
      lastRefreshedAt: new Date().toISOString(),
      user: normalizeUser(user),
      menus: menus ?? state.menus,
    })),

  setActiveHousehold: (householdId) => set({ activeHouseholdId: householdId }),

  recordEvent: ({ type, status, detail }) =>
    set((state) => {
      eventSequence += 1;
      const nextEvent: SessionDiagnosticEvent = {
        id: `evt-${eventSequence}`,
        timestampUtc: new Date().toISOString(),
        type,
        status,
        detail,
      };
      const nextEvents = [nextEvent, ...state.sessionEvents].slice(0, MAX_DIAGNOSTIC_EVENTS);
      return { sessionEvents: nextEvents };
    }),

  clearSession: () =>
    set({
      phase: 'unauthenticated',
      accessToken: null,
      accessTokenExpiresAt: null,
      lastRefreshedAt: null,
      user: null,
      menus: [],
      activeHouseholdId: null,
      sessionEvents: [],
    }),
}));
