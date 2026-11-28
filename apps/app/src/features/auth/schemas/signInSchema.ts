import { z } from 'zod';

export type SignInFormValues = {
  email: string;
  password: string;
};

export function createSignInSchema(messages: { invalidEmail: string; passwordTooShort: string }) {
  return z.object({
    email: z.email({ error: messages.invalidEmail }),
    password: z.string().min(8, { error: messages.passwordTooShort }),
  });
}
