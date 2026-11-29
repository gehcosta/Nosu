/**
 * Conventional Commits — https://www.conventionalcommits.org
 * Mensagens de commit SEMPRE em inglês, no imperativo e em minúsculas.
 * Ex.: "feat(chores): add like to completed chore occurrence"
 *
 * @type {import('@commitlint/types').UserConfig}
 */
export default {
  extends: ['@commitlint/config-conventional'],
  rules: {
    'type-enum': [
      2,
      'always',
      [
        'feat',
        'fix',
        'docs',
        'style',
        'refactor',
        'perf',
        'test',
        'build',
        'ci',
        'chore',
        'revert',
      ],
    ],
    // Escopos sugeridos (aviso, não erro): módulos de negócio e áreas técnicas.
    'scope-enum': [
      1,
      'always',
      [
        // Módulos de negócio
        'identity',
        'households',
        'chores',
        'finance',
        'calendar',
        'shopping',
        'issues',
        'goals',
        'reminders',
        'dashboard',
        'notifications',
        'activity',
        // Áreas técnicas
        'api',
        'app',
        'ui',
        'api-client',
        'db',
        'tools',
        'infra',
        'ci',
        'deps',
        'docs',
        'kb',
        'repo',
      ],
    ],
    'subject-case': [2, 'always', 'lower-case'],
    'header-max-length': [2, 'always', 100],
  },
};
