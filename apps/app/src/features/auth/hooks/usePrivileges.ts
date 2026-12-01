import type { MenuItemResponse } from '@nosu/api-client';
import { useSessionStore } from '../../../stores/useSessionStore';

export const SYSTEM_ADMINISTRATOR_ROLE = 'SystemAdministrator';
export const DEFAULT_USER_ROLE = 'User';

export function useHasRole(roleCode: string): boolean {
  return useSessionStore((state) => state.user?.roles.includes(roleCode) ?? false);
}

export function useHasPermission(permissionCode: string): boolean {
  return useSessionStore((state) => state.user?.permissions.includes(permissionCode) ?? false);
}

export function useIsSystemAdministrator(): boolean {
  return useHasRole(SYSTEM_ADMINISTRATOR_ROLE);
}

export function useAuthorizedMenus(): MenuItemResponse[] {
  return useSessionStore((state) => state.menus);
}
