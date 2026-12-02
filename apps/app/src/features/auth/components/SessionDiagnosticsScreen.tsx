import { useEffect, useMemo, useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Badge, Button, colors, radii, spacing } from '@nosu/ui';
import type { MenuItemResponse } from '@nosu/api-client';
import {
  hydrateIdentity,
  logoutSession,
  refreshSessionSingleFlight,
} from '../../../lib/auth/sessionManager';
import { inspectClientStorageHygiene } from '../../../lib/auth/storageHygiene';
import { useSessionStore } from '../../../stores/useSessionStore';
import {
  SYSTEM_ADMINISTRATOR_ROLE,
  useAuthorizedMenus,
  useIsSystemAdministrator,
} from '../hooks/usePrivileges';
import { ChangePasswordModal } from './ChangePasswordModal';
import { FormBanner } from './FormBanner';

function formatRemainingTime(expiresAtIso: string | null, nowMs: number): string | null {
  if (!expiresAtIso) {
    return null;
  }

  const diffSeconds = Math.floor((Date.parse(expiresAtIso) - nowMs) / 1000);
  if (!Number.isFinite(diffSeconds) || diffSeconds <= 0) {
    return null;
  }

  const minutes = Math.floor(diffSeconds / 60);
  const seconds = diffSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}

function formatLocalTimestamp(iso: string | null | undefined): string {
  if (!iso) {
    return '—';
  }
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) {
    return iso;
  }
  return parsed.toLocaleString('pt-BR');
}

function MenuTreeBranch({
  items,
  depth = 0,
  translateLabel,
}: {
  items: MenuItemResponse[];
  depth?: number;
  translateLabel: (key: string) => string;
}) {
  return (
    <View style={styles.menuList}>
      {items.map((item) => (
        <View key={item.code} style={[styles.menuItemRow, { paddingLeft: depth * spacing.md }]}>
          <Text style={styles.menuItemPrimary}>
            {translateLabel(item.labelKey)} ({item.code})
          </Text>
          <Text style={styles.menuItemMeta}>
            {item.route ?? 'grupo'} · {item.placement}
          </Text>
          {item.children.length > 0 ? (
            <MenuTreeBranch
              items={item.children}
              depth={depth + 1}
              translateLabel={translateLabel}
            />
          ) : null}
        </View>
      ))}
    </View>
  );
}

/**
 * Tela temporária branca de diagnóstico pós-login (Fase 1.2):
 * exibe metadados de sessão, expiração regressiva, papéis/privilégios RBAC, menus
 * e auditoria de higiene do navegador, SEM jamais exibir ou logar tokens brutos.
 */
export function SessionDiagnosticsScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const user = useSessionStore((state) => state.user);
  const hasInMemoryToken = useSessionStore((state) => Boolean(state.accessToken));
  const accessTokenExpiresAt = useSessionStore((state) => state.accessTokenExpiresAt);
  const lastRefreshedAt = useSessionStore((state) => state.lastRefreshedAt);
  const sessionEvents = useSessionStore((state) => state.sessionEvents);
  const menus = useAuthorizedMenus();
  const isSystemAdmin = useIsSystemAdministrator();

  const [nowMs, setNowMs] = useState(() => Date.now());
  const [busyAction, setBusyAction] = useState<'refresh' | 'revalidate' | 'logout' | null>(null);
  const [banner, setBanner] = useState<{ tone: 'success' | 'error'; message: string } | null>(null);
  const [changePasswordVisible, setChangePasswordVisible] = useState(false);

  useEffect(() => {
    const intervalId = setInterval(() => {
      setNowMs(Date.now());
    }, 1000);
    return () => clearInterval(intervalId);
  }, []);

  const remainingCountdown = useMemo(
    () => formatRemainingTime(accessTokenExpiresAt, nowMs),
    [accessTokenExpiresAt, nowMs],
  );

  const storageHygiene = inspectClientStorageHygiene(hasInMemoryToken);

  const handleManualRefresh = async () => {
    setBanner(null);
    setBusyAction('refresh');
    try {
      const token = await refreshSessionSingleFlight('manual');
      if (token) {
        setBanner({ tone: 'success', message: t('diagnostics.refreshSuccessNotice') });
      } else {
        setBanner({ tone: 'error', message: t('auth.errors.sessionExpired') });
      }
    } finally {
      setBusyAction(null);
    }
  };

  const handleRevalidateIdentity = async () => {
    setBanner(null);
    setBusyAction('revalidate');
    try {
      const ok = await hydrateIdentity('manual');
      if (ok) {
        setBanner({ tone: 'success', message: t('diagnostics.revalidateSuccessNotice') });
      } else {
        setBanner({ tone: 'error', message: t('auth.errors.sessionExpired') });
      }
    } finally {
      setBusyAction(null);
    }
  };

  const handleLogout = async () => {
    setBanner(null);
    setBusyAction('logout');
    try {
      await logoutSession();
      router.replace('/sign-in');
    } finally {
      setBusyAction(null);
    }
  };

  return (
    <ScrollView
      style={styles.root}
      contentContainerStyle={styles.content}
      testID="session-diagnostics-screen"
    >
      <View style={styles.headerBlock}>
        <Badge label={t('diagnostics.badge')} tone="neutral" />
        <Text accessibilityRole="header" style={styles.title}>
          {t('diagnostics.title')}
        </Text>
        <Text style={styles.subtitle}>{t('diagnostics.subtitle')}</Text>
        <Badge
          label={isSystemAdmin ? t('diagnostics.adminBadge') : t('diagnostics.userBadge')}
          tone={isSystemAdmin ? 'success' : 'neutral'}
        />
      </View>

      {banner ? (
        <FormBanner
          tone={banner.tone}
          summary={banner.message}
          testID="diagnostics-feedback-banner"
        />
      ) : null}

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.accountSectionTitle')}</Text>
        <KeyValueRow label={t('diagnostics.userIdLabel')} value={user?.id ?? '—'} monospace />
        <KeyValueRow label={t('diagnostics.displayNameLabel')} value={user?.displayName ?? '—'} />
        <KeyValueRow label={t('diagnostics.emailLabel')} value={user?.email ?? '—'} />
        <KeyValueRow
          label={t('diagnostics.emailConfirmedLabel')}
          value={user?.isEmailConfirmed ? t('diagnostics.yes') : t('diagnostics.no')}
        />
        <KeyValueRow
          label={t('diagnostics.createdAtLabel')}
          value={formatLocalTimestamp(user?.createdAt)}
        />
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.sessionSectionTitle')}</Text>
        <KeyValueRow
          label={t('diagnostics.tokenStorageLabel')}
          value={hasInMemoryToken ? t('diagnostics.tokenInMemoryOnly') : '—'}
        />
        <KeyValueRow
          label={t('diagnostics.countdownLabel')}
          value={remainingCountdown ?? t('diagnostics.expiredLabel')}
          monospace
          testID="diagnostics-countdown-value"
        />
        <KeyValueRow
          label={t('diagnostics.expiresAtUtcLabel')}
          value={accessTokenExpiresAt ?? '—'}
          monospace
          testID="diagnostics-expires-utc-value"
        />
        <KeyValueRow
          label={t('diagnostics.expiresAtLocalLabel')}
          value={formatLocalTimestamp(accessTokenExpiresAt)}
        />
        <KeyValueRow
          label={t('diagnostics.lastRefreshedLabel')}
          value={formatLocalTimestamp(lastRefreshedAt)}
        />
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.storageAuditTitle')}</Text>
        <KeyValueRow
          label={t('diagnostics.localStorageLabel')}
          value={
            storageHygiene.localStorageClean
              ? t('diagnostics.storageClean')
              : t('diagnostics.storageAlert')
          }
          testID="diagnostics-localstorage-audit"
        />
        <KeyValueRow
          label={t('diagnostics.sessionStorageLabel')}
          value={
            storageHygiene.sessionStorageClean
              ? t('diagnostics.storageClean')
              : t('diagnostics.storageAlert')
          }
          testID="diagnostics-sessionstorage-audit"
        />
        <KeyValueRow
          label={t('diagnostics.documentCookieLabel')}
          value={
            storageHygiene.documentCookieClean
              ? t('diagnostics.storageClean')
              : t('diagnostics.storageAlert')
          }
          testID="diagnostics-cookie-audit"
        />
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.rolesSectionTitle')}</Text>
        <Text style={styles.metaLine}>
          {t('diagnostics.rolesCount', { count: user?.roles.length ?? 0 })} ·{' '}
          {t('diagnostics.permissionsCount', { count: user?.permissions.length ?? 0 })}
        </Text>
        <View style={styles.chipWrap} testID="diagnostics-roles-list">
          {(user?.roles ?? []).map((role) => (
            <Badge
              key={role}
              label={role}
              tone={role === SYSTEM_ADMINISTRATOR_ROLE ? 'success' : 'neutral'}
            />
          ))}
        </View>
        <View style={styles.chipWrap} testID="diagnostics-permissions-list">
          {(user?.permissions ?? []).map((permission) => (
            <View key={permission} style={styles.codePill}>
              <Text style={styles.codePillText}>{permission}</Text>
            </View>
          ))}
        </View>
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.menusSectionTitle')}</Text>
        {menus.length === 0 ? (
          <Text style={styles.metaLine}>{t('diagnostics.menusEmpty')}</Text>
        ) : (
          <View testID="diagnostics-menus-tree">
            <MenuTreeBranch items={menus} translateLabel={(key) => t(key)} />
          </View>
        )}
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.actionsSectionTitle')}</Text>
        <View style={styles.actionsColumn}>
          <Button
            label={t('diagnostics.refreshAction')}
            loading={busyAction === 'refresh'}
            disabled={busyAction !== null}
            onPress={handleManualRefresh}
            testID="diagnostics-refresh-button"
          />
          <Button
            label={t('diagnostics.revalidateAction')}
            variant="secondary"
            loading={busyAction === 'revalidate'}
            disabled={busyAction !== null}
            onPress={handleRevalidateIdentity}
            testID="diagnostics-revalidate-button"
          />
          <Button
            label={t('diagnostics.changePasswordAction')}
            variant="secondary"
            disabled={busyAction !== null}
            onPress={() => setChangePasswordVisible(true)}
            testID="diagnostics-change-password-button"
          />
          <Button
            label={t('diagnostics.logoutAction')}
            variant="ghost"
            loading={busyAction === 'logout'}
            disabled={busyAction !== null}
            onPress={handleLogout}
            testID="diagnostics-logout-button"
          />
        </View>
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>{t('diagnostics.eventsSectionTitle')}</Text>
        {sessionEvents.length === 0 ? (
          <Text style={styles.metaLine}>{t('diagnostics.eventsEmpty')}</Text>
        ) : (
          <View style={styles.eventList} testID="diagnostics-events-log">
            {sessionEvents.map((evt) => (
              <View key={evt.id} style={styles.eventRow}>
                <Text style={styles.eventHeader}>
                  [{evt.timestampUtc}] {evt.type} ({evt.status})
                </Text>
                <Text style={styles.eventDetail}>{evt.detail}</Text>
              </View>
            ))}
          </View>
        )}
      </View>

      {changePasswordVisible ? (
        <ChangePasswordModal
          visible={changePasswordVisible}
          onClose={() => setChangePasswordVisible(false)}
          onSuccess={() =>
            setBanner({ tone: 'success', message: t('auth.changePasswordSuccessNotice') })
          }
        />
      ) : null}
    </ScrollView>
  );
}

function KeyValueRow({
  label,
  value,
  monospace = false,
  testID,
}: {
  label: string;
  value: string;
  monospace?: boolean;
  testID?: string;
}) {
  return (
    <View style={styles.kvRow}>
      <Text style={styles.kvLabel}>{label}</Text>
      <Text
        selectable
        testID={testID}
        style={[styles.kvValue, monospace ? styles.monospace : null]}
      >
        {value}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: '#FFFFFF',
  },
  content: {
    width: '100%',
    maxWidth: 720,
    alignSelf: 'center',
    paddingHorizontal: spacing.lg,
    paddingVertical: spacing.xl,
    gap: spacing.lg,
  },
  headerBlock: {
    gap: spacing.sm,
    borderBottomWidth: 1,
    borderBottomColor: colors.neutral[200],
    paddingBottom: spacing.md,
  },
  title: {
    fontSize: 24,
    fontWeight: '700',
    color: colors.neutral[900],
  },
  subtitle: {
    fontSize: 14,
    lineHeight: 20,
    color: colors.neutral[700],
  },
  section: {
    backgroundColor: '#FFFFFF',
    borderWidth: 1,
    borderColor: colors.neutral[200],
    borderRadius: radii.md,
    padding: spacing.md,
    gap: spacing.sm,
  },
  sectionTitle: {
    fontSize: 15,
    fontWeight: '700',
    color: colors.neutral[900],
  },
  metaLine: {
    fontSize: 13,
    color: colors.neutral[700],
  },
  kvRow: {
    gap: 2,
    paddingVertical: spacing.xs,
    borderBottomWidth: 1,
    borderBottomColor: colors.neutral[100],
  },
  kvLabel: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.neutral[500],
  },
  kvValue: {
    fontSize: 14,
    color: colors.neutral[900],
  },
  monospace: {
    fontFamily: 'monospace',
    fontSize: 13,
  },
  chipWrap: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.xs,
  },
  codePill: {
    backgroundColor: colors.neutral[100],
    borderRadius: radii.sm,
    paddingHorizontal: spacing.sm,
    paddingVertical: spacing.xs,
  },
  codePillText: {
    fontFamily: 'monospace',
    fontSize: 12,
    color: colors.neutral[700],
  },
  menuList: {
    gap: spacing.xs,
  },
  menuItemRow: {
    gap: 2,
    paddingVertical: spacing.xs,
  },
  menuItemPrimary: {
    fontSize: 14,
    fontWeight: '600',
    color: colors.neutral[900],
  },
  menuItemMeta: {
    fontSize: 12,
    color: colors.neutral[500],
  },
  actionsColumn: {
    gap: spacing.sm,
  },
  eventList: {
    gap: spacing.xs,
  },
  eventRow: {
    padding: spacing.sm,
    borderRadius: radii.sm,
    backgroundColor: colors.neutral[50],
    borderWidth: 1,
    borderColor: colors.neutral[200],
    gap: 2,
  },
  eventHeader: {
    fontFamily: 'monospace',
    fontSize: 11,
    fontWeight: '600',
    color: colors.neutral[900],
  },
  eventDetail: {
    fontFamily: 'monospace',
    fontSize: 11,
    color: colors.neutral[700],
  },
});
