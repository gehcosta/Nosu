import { StyleSheet, Text } from 'react-native';
import { useTranslation } from 'react-i18next';
import { Card, colors } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';

export const choreKeys = {
  all: (householdId: string) => ['households', householdId, 'chores'] as const,
  occurrences: (householdId: string) => [...choreKeys.all(householdId), 'occurrences'] as const,
};

export function ChoresScreen() {
  const { t } = useTranslation();

  return (
    <ScreenContainer title={t('chores.title')} subtitle={t('chores.subtitle')}>
      <Card>
        <Text style={styles.emptyText}>{t('chores.emptyState')}</Text>
      </Card>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  emptyText: {
    fontSize: 15,
    color: colors.neutral[700],
  },
});
