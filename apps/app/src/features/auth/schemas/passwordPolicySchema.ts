import { z } from 'zod';

export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_MAX_LENGTH = 128;

export type PasswordPolicyMessages = {
  tooShort: string;
  tooLong: string;
  missingUppercase: string;
  missingLowercase: string;
  missingDigit: string;
  missingSpecialCharacter: string;
  invalidCharacters: string;
};

export type PasswordRuleEvaluation = {
  minLength: boolean;
  maxLength: boolean;
  hasUppercase: boolean;
  hasLowercase: boolean;
  hasDigit: boolean;
  hasSpecialCharacter: boolean;
  hasNoInvalidCharacters: boolean;
};

const UPPERCASE_REGEX = /\p{Lu}/u;
const LOWERCASE_REGEX = /\p{Ll}/u;
const DIGIT_REGEX = /[0-9]/;
const LETTER_REGEX = /\p{L}/u;
const CONTROL_OR_NON_SPACE_WHITESPACE_REGEX = /[\p{Cc}\p{Cf}]|[^\S ]/u;

export function evaluatePasswordPolicy(password: string): PasswordRuleEvaluation {
  let hasUppercase = false;
  let hasLowercase = false;
  let hasDigit = false;
  let hasSpecialCharacter = false;
  let hasInvalidCharacters = false;

  for (const ch of password) {
    if (ch !== ' ' && CONTROL_OR_NON_SPACE_WHITESPACE_REGEX.test(ch)) {
      hasInvalidCharacters = true;
      continue;
    }

    if (UPPERCASE_REGEX.test(ch)) {
      hasUppercase = true;
    } else if (LOWERCASE_REGEX.test(ch)) {
      hasLowercase = true;
    } else if (DIGIT_REGEX.test(ch)) {
      hasDigit = true;
    } else if (ch !== ' ' && !LETTER_REGEX.test(ch)) {
      hasSpecialCharacter = true;
    }
  }

  return {
    minLength: password.length >= PASSWORD_MIN_LENGTH,
    maxLength: password.length <= PASSWORD_MAX_LENGTH,
    hasUppercase,
    hasLowercase,
    hasDigit,
    hasSpecialCharacter,
    hasNoInvalidCharacters: !hasInvalidCharacters,
  };
}

/**
 * Validação Zod espelhando exatamente `PasswordPolicy.cs` (RN-AUTH-02):
 * 8–128 caracteres, espaços simples permitidos sem `.trim()`, maiúscula,
 * minúscula, dígito, caractere especial imprimível e sem caracteres de controle.
 */
export function createStrongPasswordSchema(messages: PasswordPolicyMessages) {
  return z.string().superRefine((value, ctx) => {
    const check = evaluatePasswordPolicy(value);

    if (!check.minLength) {
      ctx.addIssue({ code: 'custom', message: messages.tooShort });
    }
    if (!check.maxLength) {
      ctx.addIssue({ code: 'custom', message: messages.tooLong });
    }
    if (!check.hasUppercase) {
      ctx.addIssue({ code: 'custom', message: messages.missingUppercase });
    }
    if (!check.hasLowercase) {
      ctx.addIssue({ code: 'custom', message: messages.missingLowercase });
    }
    if (!check.hasDigit) {
      ctx.addIssue({ code: 'custom', message: messages.missingDigit });
    }
    if (!check.hasSpecialCharacter) {
      ctx.addIssue({ code: 'custom', message: messages.missingSpecialCharacter });
    }
    if (!check.hasNoInvalidCharacters) {
      ctx.addIssue({ code: 'custom', message: messages.invalidCharacters });
    }
  });
}
