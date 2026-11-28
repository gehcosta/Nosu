import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { usePathname, useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { breakpoints, colors, MIN_TOUCH_TARGET, radii, spacing } from '@nosu/ui';

export type AppShellProps = {
  children: ReactNode;
};

type NavItem = {
  href: '/' | '/chores' | '/settings';
  matchPrefix: string;
  labelKey: 'nav.dashboard' | 'nav.chores' | 'nav.settings';
};

const NAV_ITEMS: readonly NavItem[] = [
  { href: '/', matchPrefix: '/', labelKey: 'nav.dashboard' },
  { href: '/chores', matchPrefix: '/chores', labelKey: 'nav.chores' },
  { href: '/settings', matchPrefix: '/settings', labelKey: 'nav.settings' },
];

export function AppShell({ children }: AppShellProps) {
  const { width } = useWindowDimensions();
  const pathname = usePathname();
  const router = useRouter();
  const { t } = useTranslation();

  const isDesktop = width >= breakpoints.md;

  const isActiveRoute = (item: NavItem) =>
    item.matchPrefix === '/' ? pathname === '/' : pathname.startsWith(item.matchPrefix);

  return (
    <View style={[styles.root, isDesktop ? styles.rootDesktop : styles.rootMobile]}>
      {isDesktop ? (
        <View accessibilityLabel={t('nav.navigationLabel')} style={styles.sidebar}>
          <View style={styles.brandBlock}>
            <Text style={styles.brandTitle}>{t('app.brand')}</Text>
            <Text style={styles.brandTagline}>{t('app.tagline')}</Text>
          </View>
          <View style={styles.navListColumn}>
            {NAV_ITEMS.map((item) => {
              const active = isActiveRoute(item);
              const label = t(item.labelKey);
              return (
                <Pressable
                  key={item.href}
                  accessibilityRole="tab"
                  accessibilityLabel={label}
                  accessibilityState={{ selected: active }}
                  onPress={() => router.push(item.href)}
                  style={[styles.navButton, active ? styles.navButtonActive : null]}
                >
                  <Text style={[styles.navText, active ? styles.navTextActive : null]}>
                    {label}
                  </Text>
                </Pressable>
              );
            })}
          </View>
        </View>
      ) : null}

      <View style={styles.main}>{children}</View>

      {!isDesktop ? (
        <View accessibilityLabel={t('nav.navigationLabel')} style={styles.bottomBar}>
          {NAV_ITEMS.map((item) => {
            const active = isActiveRoute(item);
            const label = t(item.labelKey);
            return (
              <Pressable
                key={item.href}
                accessibilityRole="tab"
                accessibilityLabel={label}
                accessibilityState={{ selected: active }}
                onPress={() => router.push(item.href)}
                style={[styles.bottomTab, active ? styles.navButtonActive : null]}
              >
                <Text style={[styles.navText, active ? styles.navTextActive : null]}>{label}</Text>
              </Pressable>
            );
          })}
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: colors.neutral[50],
  },
  rootDesktop: {
    flexDirection: 'row',
  },
  rootMobile: {
    flexDirection: 'column',
  },
  sidebar: {
    width: 260,
    backgroundColor: colors.neutral[0],
    borderRightWidth: 1,
    borderRightColor: colors.neutral[200],
    padding: spacing.xl,
    gap: spacing.xl,
  },
  brandBlock: {
    gap: spacing.xs,
  },
  brandTitle: {
    fontSize: 22,
    fontWeight: '700',
    color: colors.brand[700],
  },
  brandTagline: {
    fontSize: 13,
    color: colors.neutral[700],
  },
  navListColumn: {
    gap: spacing.xs,
  },
  main: {
    flex: 1,
  },
  bottomBar: {
    flexDirection: 'row',
    backgroundColor: colors.neutral[0],
    borderTopWidth: 1,
    borderTopColor: colors.neutral[200],
    paddingHorizontal: spacing.sm,
    paddingVertical: spacing.xs,
    gap: spacing.xs,
  },
  navButton: {
    minHeight: MIN_TOUCH_TARGET,
    paddingHorizontal: spacing.md,
    borderRadius: radii.md,
    justifyContent: 'center',
  },
  bottomTab: {
    flex: 1,
    minHeight: MIN_TOUCH_TARGET,
    borderRadius: radii.md,
    alignItems: 'center',
    justifyContent: 'center',
  },
  navButtonActive: {
    backgroundColor: colors.brand[50],
  },
  navText: {
    fontSize: 14,
    fontWeight: '600',
    color: colors.neutral[700],
  },
  navTextActive: {
    color: colors.brand[700],
  },
});
