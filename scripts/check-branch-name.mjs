#!/usr/bin/env node
/**
 * Valida o nome da branch atual segundo o fluxo do projeto:
 *   - main            → branch principal (protegida no GitHub)
 *   - feat/<slug>     → toda implementação (feature, correção, docs, setup…)
 *
 * <slug>: minúsculas, números e hífens. Ex.: feat/chores-likes
 * Uso: node scripts/check-branch-name.mjs [nome-da-branch]
 */
import { execSync } from 'node:child_process';

const branch =
  process.argv[2] ??
  process.env.GITHUB_HEAD_REF ??
  execSync('git rev-parse --abbrev-ref HEAD', { encoding: 'utf8' }).trim();

const pattern = /^(main|feat\/[a-z0-9]+(?:-[a-z0-9]+)*)$/;

if (!pattern.test(branch)) {
  console.error(
    `\n✖ Nome de branch inválido: "${branch}"\n` +
      '  Permitido: "main" ou "feat/<slug-em-kebab-case>" (ex.: feat/chores-likes).\n',
  );
  process.exit(1);
}

console.log(`✔ Branch válida: ${branch}`);

