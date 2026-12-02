import { z } from 'zod';
import {
  createStrongPasswordSchema,
  PASSWORD_MAX_LENGTH,
  type PasswordPolicyMessages,
} from './passwordPolicySchema';

const CONTROL_CHAR_REGEX = /[\p{Cc}]/u;

export type SignInFormValues = {
  email: string;
  password: string;
};

export type SignUpFormValues = {
  displayName: string;
  email: string;
  password: string;
};

export type ForgotPasswordFormValues = {
  email: string;
};

export type ResetPasswordFormValues = {
  newPassword: string;
  confirmPassword: string;
};

export type ChangePasswordFormValues = {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
};

export function createEmailFieldSchema(invalidEmailMessage: string) {
  return z
    .string()
    .trim()
    .max(254, { error: invalidEmailMessage })
    .pipe(z.email({ error: invalidEmailMessage }));
}

export function createDisplayNameFieldSchema(messages: {
  nameRequired: string;
  nameTooLong: string;
  nameInvalid: string;
}) {
  return z
    .string()
    .trim()
    .min(1, { error: messages.nameRequired })
    .max(100, { error: messages.nameTooLong })
    .refine((value) => !CONTROL_CHAR_REGEX.test(value), {
      error: messages.nameInvalid,
    });
}

export function createSignInSchema(messages: {
  invalidEmail: string;
  passwordRequired?: string;
  passwordTooShort?: string;
  passwordTooLong?: string;
}) {
  const requiredMsg =
    messages.passwordRequired ?? messages.passwordTooShort ?? 'Informe sua senha.';
  const tooLongMsg = messages.passwordTooLong ?? requiredMsg;

  return z.object({
    email: createEmailFieldSchema(messages.invalidEmail),
    // Login nunca aplica .trim() nem regras de composição para preservar frases-senha e não vazar política.
    password: z
      .string()
      .min(1, { error: requiredMsg })
      .max(PASSWORD_MAX_LENGTH, { error: tooLongMsg }),
  });
}

export function createSignUpSchema(
  messages: PasswordPolicyMessages & {
    nameRequired: string;
    nameTooLong: string;
    nameInvalid: string;
    invalidEmail: string;
  },
) {
  return z.object({
    displayName: createDisplayNameFieldSchema(messages),
    email: createEmailFieldSchema(messages.invalidEmail),
    password: createStrongPasswordSchema(messages),
  });
}

export function createForgotPasswordSchema(messages: { invalidEmail: string }) {
  return z.object({
    email: createEmailFieldSchema(messages.invalidEmail),
  });
}

export function createResetPasswordSchema(
  messages: PasswordPolicyMessages & {
    confirmPasswordMismatch: string;
  },
) {
  return z
    .object({
      newPassword: createStrongPasswordSchema(messages),
      confirmPassword: z.string(),
    })
    .refine((values) => values.newPassword === values.confirmPassword, {
      path: ['confirmPassword'],
      error: messages.confirmPasswordMismatch,
    });
}

export function createChangePasswordSchema(
  messages: PasswordPolicyMessages & {
    currentPasswordRequired: string;
    confirmPasswordMismatch: string;
    sameAsCurrent: string;
  },
) {
  return z
    .object({
      currentPassword: z
        .string()
        .min(1, { error: messages.currentPasswordRequired })
        .max(PASSWORD_MAX_LENGTH, { error: messages.tooLong }),
      newPassword: createStrongPasswordSchema(messages),
      confirmPassword: z.string(),
    })
    .refine((values) => values.newPassword === values.confirmPassword, {
      path: ['confirmPassword'],
      error: messages.confirmPasswordMismatch,
    })
    .refine((values) => values.newPassword !== values.currentPassword, {
      path: ['newPassword'],
      error: messages.sameAsCurrent,
    });
}
