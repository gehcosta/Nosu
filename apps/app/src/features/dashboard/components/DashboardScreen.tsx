import { StyleSheet, Text, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Badge, Button, Card, colors, spacing } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { useSystemStatus } from '../hooks/useSystemStatus';

export function DashboardScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const { data, isLoading, isError } = useSystemStatus();

  return (
    <ScreenContainer title={t('dashboard.title')} subtitle={t('dashboard.subtitle')}>
      <Card>
        <Text style={styles.sectionTitle}>{t('dashboard.apiStatusTitle')}</Text>
        {isLoading ? (
          <Badge label={t('dashboard.apiChecking')} tone="neutral" />
        ) : isError || !data ? (
          <Badge label={t('dashboard.apiOffline')} tone="warning" />
        ) : (
          <Badge label={t('dashboard.apiOnline', { version: data.version })} tone="success" />
        )}
      </Card>

      <Card>
        <Text style={styles.sectionTitle}>{t('dashboard.quickActionsTitle')}</Text>
        <View style={styles.actions}>
          <Button label={t('dashboard.openSignIn')} onPress={() => router.push('/sign-in')} />
          <Button
            label={t('dashboard.openOnboarding')}
            variant="secondary"
            onPress={() => router.push('/setup-household')}
          />
        </View>
      </Card>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  sectionTitle: {
    fontSize: 16,
    fontWeight: '600',
    color: colors.neutral[900],
  },
  actions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.md,
  },
});
