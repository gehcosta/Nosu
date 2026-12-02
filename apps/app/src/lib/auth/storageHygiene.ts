export type StorageHygieneReport = {
  checkedAtUtc: string;
  inMemoryTokenPresent: boolean;
  localStorageClean: boolean;
  sessionStorageClean: boolean;
  documentCookieClean: boolean;
  findings: string[];
};

const SENSITIVE_PATTERNS = [
  /nosu_rt/i,
  /access[_-]?token/i,
  /refresh[_-]?token/i,
  /\beyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\b/,
];

function scanWebStorage(storage: Storage | undefined, label: string, findings: string[]): boolean {
  if (!storage) {
    return true;
  }

  let clean = true;
  try {
    for (let i = 0; i < storage.length; i += 1) {
      const key = storage.key(i);
      if (!key) continue;
      const value = storage.getItem(key) ?? '';
      if (SENSITIVE_PATTERNS.some((pattern) => pattern.test(key) || pattern.test(value))) {
        clean = false;
        findings.push(`${label}:${key}`);
      }
    }
  } catch {
    return true;
  }

  return clean;
}

export function inspectClientStorageHygiene(hasInMemoryToken: boolean): StorageHygieneReport {
  const findings: string[] = [];

  const localStorageRef = typeof window !== 'undefined' ? window.localStorage : undefined;
  const sessionStorageRef = typeof window !== 'undefined' ? window.sessionStorage : undefined;

  const localStorageClean = scanWebStorage(localStorageRef, 'localStorage', findings);
  const sessionStorageClean = scanWebStorage(sessionStorageRef, 'sessionStorage', findings);

  let documentCookieClean = true;
  if (typeof document !== 'undefined' && typeof document.cookie === 'string') {
    const cookieStr = document.cookie;
    if (SENSITIVE_PATTERNS.some((pattern) => pattern.test(cookieStr))) {
      documentCookieClean = false;
      findings.push('document.cookie');
    }
  }

  return {
    checkedAtUtc: new Date().toISOString(),
    inMemoryTokenPresent: hasInMemoryToken,
    localStorageClean,
    sessionStorageClean,
    documentCookieClean,
    findings,
  };
}
