import { useQuery } from '@tanstack/react-query';
import type { SystemStatusResponse } from '@nosu/api-client';
import { apiClient } from '../../../lib/api';

export const systemKeys = {
  all: ['system'] as const,
  status: () => [...systemKeys.all, 'status'] as const,
};

export function useSystemStatus() {
  return useQuery<SystemStatusResponse>({
    queryKey: systemKeys.status(),
    queryFn: async ({ signal }) => {
      const { data, error } = await apiClient.GET('/api/v1/status', { signal });
      if (error || !data) {
        throw new Error('Failed to fetch system status');
      }
      return data;
    },
  });
}
