import { useMemo } from 'react';
import { StyleSheet, View } from 'react-native';
import { useRouter } from 'expo-router';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { createSignInSchema, type SignInFormValues } from '../schemas/signInSchema';

export function SignInScreen() {
  const { t } = useTranslation();
  const router = useRouter();

  const schema = useMemo(
    () =>
      createSignInSchema({
        invalidEmail: t('auth.validation.invalidEmail'),
        passwordTooShort: t('auth.validation.passwordTooShort'),
      }),
    [t],
  );

  const {
    control,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<SignInFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: '',
      password: '',
    },
  });

  const onSubmit = (_values: SignInFormValues) => {
    router.replace('/');
  };

  return (
    <ScreenContainer title={t('auth.signInTitle')} subtitle={t('auth.signInSubtitle')}>
      <Card style={styles.formCard}>
        <Controller
          control={control}
          name="email"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.emailLabel')}
              placeholder={t('auth.emailPlaceholder')}
              keyboardType="email-address"
              autoComplete="email"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.email?.message}
              testID="signin-email-input"
            />
          )}
        />

        <Controller
          control={control}
          name="password"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.passwordLabel')}
              placeholder={t('auth.passwordPlaceholder')}
              secureTextEntry
              autoComplete="password"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.password?.message}
              testID="signin-password-input"
            />
          )}
        />

        <Button
          label={t('auth.signInAction')}
          loading={isSubmitting}
          onPress={handleSubmit(onSubmit)}
          testID="signin-submit-button"
        />

        <View style={styles.links}>
          <Button
            label={t('auth.goToForgotPassword')}
            variant="ghost"
            onPress={() => router.push('/forgot-password')}
          />
          <Button
            label={t('auth.goToSignUp')}
            variant="secondary"
            onPress={() => router.push('/sign-up')}
          />
        </View>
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
  links: {
    gap: spacing.sm,
  },
});
