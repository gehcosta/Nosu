import { create } from 'zustand';

export type SessionUser = {
  id: string;
  email: string;
  displayName: string;
};

export type SessionState = {
  accessToken: string | null;
  user: SessionUser | null;
  activeHouseholdId: string | null;
  setSession: (payload: { accessToken: string; user: SessionUser }) => void;
  setActiveHousehold: (householdId: string | null) => void;
  clearSession: () => void;
};

/**
 * Sessão mantida exclusivamente em memória (ADR-0006):
 * o access token nunca é gravado em localStorage.
 */
export const useSessionStore = create<SessionState>((set) => ({
  accessToken: null,
  user: null,
  activeHouseholdId: null,
  setSession: ({ accessToken, user }) => set({ accessToken, user }),
  setActiveHousehold: (householdId) => set({ activeHouseholdId: householdId }),
  clearSession: () =>
    set({
      accessToken: null,
      user: null,
      activeHouseholdId: null,
    }),
}));
