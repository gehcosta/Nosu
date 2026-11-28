/**
 * Shared TypeScript strict rules for Nōsu packages and apps.
 */
export const nosuTypeScriptRules = {
  '@typescript-eslint/no-explicit-any': 'error',
  '@typescript-eslint/no-unused-vars': [
    'error',
    {
      argsIgnorePattern: '^_',
      varsIgnorePattern: '^_',
    },
  ],
};

export default nosuTypeScriptRules;
