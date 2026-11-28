import { useState } from 'react';
import { StyleSheet } from 'react-native';
import { useRouter } from 'expo-router';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';

export function SignUpScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  return (
    <ScreenContainer title={t('auth.signUpTitle')} subtitle={t('auth.signUpSubtitle')}>
      <Card style={styles.formCard}>
        <TextField
          label={t('auth.nameLabel')}
          placeholder={t('auth.namePlaceholder')}
          autoCapitalize="words"
          value={displayName}
          onChangeText={setDisplayName}
        />
        <TextField
          label={t('auth.emailLabel')}
          placeholder={t('auth.emailPlaceholder')}
          keyboardType="email-address"
          value={email}
          onChangeText={setEmail}
        />
        <TextField
          label={t('auth.passwordLabel')}
          placeholder={t('auth.passwordPlaceholder')}
          secureTextEntry
          value={password}
          onChangeText={setPassword}
        />
        <Button label={t('auth.signUpAction')} onPress={() => router.push('/setup-household')} />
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
