import { useSessionStore } from '../useSessionStore';

describe('useSessionStore', () => {
  beforeEach(() => {
    useSessionStore.getState().clearSession();
  });

  it('stores access token and active household in memory and clears cleanly', () => {
    useSessionStore.getState().setSession({
      accessToken: 'jwt-in-memory',
      user: {
        id: '01950000-0000-7000-8000-000000000001',
        email: 'morador@nosu.app',
        displayName: 'Geovanne',
      },
    });
    useSessionStore.getState().setActiveHousehold('01950000-0000-7000-8000-000000000002');

    expect(useSessionStore.getState().accessToken).toBe('jwt-in-memory');
    expect(useSessionStore.getState().activeHouseholdId).toBe(
      '01950000-0000-7000-8000-000000000002',
    );

    useSessionStore.getState().clearSession();

    expect(useSessionStore.getState().accessToken).toBeNull();
    expect(useSessionStore.getState().user).toBeNull();
    expect(useSessionStore.getState().activeHouseholdId).toBeNull();
  });
});
