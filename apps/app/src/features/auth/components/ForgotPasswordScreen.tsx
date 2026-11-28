import { useState } from 'react';
import { StyleSheet } from 'react-native';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';

export function ForgotPasswordScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const [email, setEmail] = useState('');

  return (
    <ScreenContainer
      title={t('auth.forgotPasswordTitle')}
      subtitle={t('auth.forgotPasswordSubtitle')}
    >
      <Card style={styles.formCard}>
        <TextField
          label={t('auth.emailLabel')}
          placeholder={t('auth.emailPlaceholder')}
          keyboardType="email-address"
          value={email}
          onChangeText={setEmail}
        />
        <Button label={t('auth.sendRecoveryAction')} onPress={() => router.push('/sign-in')} />
        <Button
          label={t('auth.goToSignIn')}
          variant="ghost"
          onPress={() => router.push('/sign-in')}
        />
      </Card>
    </ScreenContainer>
  );
}

const styles = StyleSheet.create({
  formCard: {
    maxWidth: 480,
    width: '100%',
    gap: spacing.lg,
  },
});
