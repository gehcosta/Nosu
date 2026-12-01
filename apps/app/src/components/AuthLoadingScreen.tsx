import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';
import { useTranslation } from 'react-i18next';
import { colors, spacing } from '@nosu/ui';

export function AuthLoadingScreen() {
  const { t } = useTranslation();

  return (
    <View style={styles.root} accessibilityRole="progressbar" testID="auth-loading-screen">
      <ActivityIndicator size="large" color={colors.brand[600]} />
      <Text style={styles.label}>{t('app.initializingSession')}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: '#FFFFFF',
    alignItems: 'center',
    justifyContent: 'center',
    padding: spacing.xl,
    gap: spacing.md,
  },
  label: {
    fontSize: 15,
    color: colors.neutral[700],
    textAlign: 'center',
  },
});
