import { breakpoints, colors, MIN_TOUCH_TARGET, radii, spacing, tokens } from '@nosu/ui';

export const appTheme = {
  ...tokens,
  defaultTimezone: 'America/Sao_Paulo',
  defaultCurrency: 'BRL',
} as const;

export { breakpoints, colors, MIN_TOUCH_TARGET, radii, spacing };
