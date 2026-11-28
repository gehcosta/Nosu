import { defineConfig } from 'eslint/config';
import expoConfig from 'eslint-config-expo/flat.js';
import { nosuTypeScriptRules } from '@nosu/config/eslint';

export default defineConfig([
  expoConfig,
  {
    ignores: [
      'dist/**',
      '.expo/**',
      'coverage/**',
      'babel.config.js',
      'metro.config.js',
      'tailwind.config.js',
      'jest.config.cjs',
    ],
  },
  {
    files: ['**/*.ts', '**/*.tsx'],
    rules: {
      ...nosuTypeScriptRules,
    },
  },
]);
