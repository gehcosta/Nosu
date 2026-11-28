import { StyleSheet, Text } from 'react-native';
import { useTranslation } from 'react-i18next';
import { Card, colors } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';

export function SettingsScreen() {
  const { t } = useTranslation();

  return (
    <ScreenContainer title={t('settings.title')} subtitle={t('settings.subtitle')}>
      <Card>
        <Text style={styles.infoText}>{t('settings.timezoneLabel')}</Text>
        <Text style={styles.infoText}>{t('settings.currencyLabel')}</Text>
      </Card>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  infoText: {
    fontSize: 15,
    color: colors.neutral[700],
  },
});
