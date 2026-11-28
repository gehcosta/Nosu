import { StyleSheet, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';

export function OnboardingScreen() {
  const { t } = useTranslation();
  const router = useRouter();

  return (
    <ScreenContainer title={t('onboarding.title')} subtitle={t('onboarding.subtitle')}>
      <Card style={styles.card}>
        <View style={styles.actions}>
          <Button
            label={t('onboarding.createHouseholdAction')}
            onPress={() => router.replace('/')}
          />
          <Button
            label={t('onboarding.joinHouseholdAction')}
            variant="secondary"
            onPress={() => router.replace('/')}
          />
        </View>
      </Card>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  card: {
    maxWidth: 520,
    width: '100%',
  },
  actions: {
    gap: spacing.md,
  },
});
