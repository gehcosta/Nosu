import type { TFunction } from 'i18next';
import type { ProblemDetailsResponse } from '@nosu/api-client';

const ERROR_CODE_TO_I18N_KEY: Record<string, string> = {
  'Identity.User.EmailAlreadyInUse': 'auth.errors.emailAlreadyInUse',
  'Identity.User.InvalidEmail': 'auth.validation.invalidEmail',
  'Identity.User.InvalidDisplayName': 'auth.validation.nameInvalid',
  'Identity.User.InvalidCurrentPassword': 'auth.errors.invalidCurrentPassword',
  'Identity.User.NotFound': 'auth.errors.unexpected',
  'Identity.Password.TooShort': 'auth.validation.passwordTooShort',
  'Identity.Password.TooLong': 'auth.validation.passwordTooLong',
  'Identity.Password.MissingUppercase': 'auth.validation.passwordMissingUppercase',
  'Identity.Password.MissingLowercase': 'auth.validation.passwordMissingLowercase',
  'Identity.Password.MissingDigit': 'auth.validation.passwordMissingDigit',
  'Identity.Password.MissingSpecialCharacter': 'auth.validation.passwordMissingSpecial',
  'Identity.Password.InvalidCharacters': 'auth.validation.passwordInvalidCharacters',
  'Identity.Password.TooCommon': 'auth.errors.passwordTooCommon',
  'Identity.Password.SameAsCurrent': 'auth.errors.passwordSameAsCurrent',
  'Identity.Auth.InvalidCredentials': 'auth.errors.invalidCredentials',
  'Identity.Auth.InvalidRefreshToken': 'auth.errors.sessionExpired',
  'Identity.Auth.InvalidPasswordResetToken': 'auth.errors.invalidResetToken',
  'Identity.Auth.CsrfValidationFailed': 'auth.errors.csrfBlocked',
  'Identity.Auth.Unauthorized': 'auth.errors.unauthorized',
  'Identity.Role.InvalidScope': 'auth.errors.unexpected',
  'RateLimit.Exceeded': 'auth.errors.rateLimited',
  'Server.Failure': 'auth.errors.unexpected',
};

export type TranslatedApiError = {
  summary: string;
  details: string[];
  codes: string[];
  status?: number;
  traceId?: string;
};

function isProblemObject(value: unknown): value is ProblemDetailsResponse {
  return typeof value === 'object' && value !== null;
}

export function translateProblemDetails(
  t: TFunction,
  rawError: unknown,
  options?: { status?: number; retryAfterSeconds?: number | null },
): TranslatedApiError {
  const problem = isProblemObject(rawError) ? rawError : undefined;
  const status = problem?.status ?? options?.status;
  const traceId = typeof problem?.traceId === 'string' ? problem.traceId : undefined;

  if (!problem && status === undefined) {
    return {
      summary: t('auth.errors.networkError'),
      details: [],
      codes: [],
    };
  }

  if (status === 429 || problem?.title === 'RateLimit.Exceeded') {
    const summary =
      options?.retryAfterSeconds && options.retryAfterSeconds > 0
        ? t('auth.errors.rateLimitedWithRetry', { seconds: options.retryAfterSeconds })
        : t('auth.errors.rateLimited');

    return {
      summary,
      details: [],
      codes: ['RateLimit.Exceeded'],
      status: 429,
      traceId,
    };
  }

  if (status !== undefined && status >= 500) {
    return {
      summary: traceId
        ? t('auth.errors.unexpectedWithTrace', { traceId })
        : t('auth.errors.unexpected'),
      details: [],
      codes: ['Server.Failure'],
      status,
      traceId,
    };
  }

  const collectedCodes: string[] = [];
  if (problem?.errors && typeof problem.errors === 'object') {
    for (const code of Object.keys(problem.errors)) {
      if (ERROR_CODE_TO_I18N_KEY[code] && !collectedCodes.includes(code)) {
        collectedCodes.push(code);
      }
    }
  }

  const titleCode = typeof problem?.title === 'string' ? problem.title : undefined;
  if (titleCode && ERROR_CODE_TO_I18N_KEY[titleCode] && !collectedCodes.includes(titleCode)) {
    collectedCodes.unshift(titleCode);
  }

  if (collectedCodes.length > 0) {
    const messages = collectedCodes
      .map((code) => ERROR_CODE_TO_I18N_KEY[code])
      .filter((key): key is string => typeof key === 'string')
      .map((key) => t(key));

    const [firstMessage, ...restMessages] = messages;
    return {
      summary: firstMessage ?? t('auth.errors.unexpected'),
      details: restMessages,
      codes: collectedCodes,
      status,
      traceId,
    };
  }

  if (status === 401) {
    return {
      summary: t('auth.errors.invalidCredentials'),
      details: [],
      codes: ['Identity.Auth.Unauthorized'],
      status,
      traceId,
    };
  }

  if (status === 403) {
    return {
      summary: t('auth.errors.forbidden'),
      details: [],
      codes: ['Identity.Auth.Forbidden'],
      status,
      traceId,
    };
  }

  return {
    summary: traceId
      ? t('auth.errors.unexpectedWithTrace', { traceId })
      : t('auth.errors.unexpected'),
    details: [],
    codes: [],
    status,
    traceId,
  };
}

export function parseRetryAfterSeconds(response?: Response): number | null {
  const raw = response?.headers?.get?.('Retry-After');
  if (!raw) {
    return null;
  }

  const parsed = Number.parseInt(raw, 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
}
