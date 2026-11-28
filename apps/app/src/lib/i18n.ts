import { createInstance } from 'i18next';
import { initReactI18next } from 'react-i18next';
import ptBRCommon from '../locales/pt-BR/common.json';

export const defaultNS = 'common';

export const resources = {
  'pt-BR': {
    common: ptBRCommon,
  },
} as const;

export const i18n = createInstance();

void i18n.use(initReactI18next).init({
  resources,
  lng: 'pt-BR',
  fallbackLng: 'pt-BR',
  defaultNS,
  initAsync: false,
  interpolation: {
    escapeValue: false,
  },
});
