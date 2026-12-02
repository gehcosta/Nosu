import { useMemo, useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { useRouter } from 'expo-router';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, colors, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { getApiClient } from '../../../lib/auth/sessionManager';
import { createSignUpSchema, type SignUpFormValues } from '../schemas/authSchemas';
import {
  parseRetryAfterSeconds,
  translateProblemDetails,
  type TranslatedApiError,
} from '../utils/problemDetails';
import { FormBanner } from './FormBanner';

export function SignUpScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const [apiError, setApiError] = useState<TranslatedApiError | null>(null);

  const schema = useMemo(
    () =>
      createSignUpSchema({
        nameRequired: t('auth.validation.nameRequired'),
        nameTooLong: t('auth.validation.nameTooLong'),
        nameInvalid: t('auth.validation.nameInvalid'),
        invalidEmail: t('auth.validation.invalidEmail'),
        tooShort: t('auth.validation.passwordTooShort'),
        tooLong: t('auth.validation.passwordTooLong'),
        missingUppercase: t('auth.validation.passwordMissingUppercase'),
        missingLowercase: t('auth.validation.passwordMissingLowercase'),
        missingDigit: t('auth.validation.passwordMissingDigit'),
        missingSpecialCharacter: t('auth.validation.passwordMissingSpecial'),
        invalidCharacters: t('auth.validation.passwordInvalidCharacters'),
      }),
    [t],
  );

  const {
    control,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<SignUpFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      displayName: '',
      email: '',
      password: '',
    },
  });

  const onSubmit = async (values: SignUpFormValues) => {
    setApiError(null);

    try {
      const client = getApiClient();
      const normalizedEmail = values.email.trim();
      const { error, response } = await client.POST('/api/v1/auth/register', {
        body: {
          displayName: values.displayName.trim(),
          email: normalizedEmail,
          // Preserva espaços simples sem trim para frases-senha (RN-AUTH-02).
          password: values.password,
        },
      });

      if (!response.ok) {
        setApiError(
          translateProblemDetails(t, error, {
            status: response.status,
            retryAfterSeconds: parseRetryAfterSeconds(response),
          }),
        );
        return;
      }

      router.replace({
        pathname: '/sign-in',
        params: { email: normalizedEmail, notice: 'registered' },
      });
    } catch {
      setApiError(translateProblemDetails(t, undefined));
    }
  };

  return (
    <ScreenContainer title={t('auth.signUpTitle')} subtitle={t('auth.signUpSubtitle')}>
      <Card style={styles.formCard}>
        {apiError ? (
          <FormBanner
            tone="error"
            summary={apiError.summary}
            details={apiError.details}
            testID="signup-error-banner"
          />
        ) : null}

        <Controller
          control={control}
          name="displayName"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.nameLabel')}
              placeholder={t('auth.namePlaceholder')}
              autoCapitalize="words"
              autoComplete="name"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.displayName?.message}
              testID="signup-name-input"
            />
          )}
        />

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
              testID="signup-email-input"
            />
          )}
        />

        <Controller
          control={control}
          name="password"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.passwordLabel')}
              placeholder={t('auth.newPasswordPlaceholder')}
              secureTextEntry
              autoComplete="new-password"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.password?.message}
              testID="signup-password-input"
            />
          )}
        />

        <Text style={styles.hint}>{t('auth.passwordHint')}</Text>

        <Button
          label={t('auth.signUpAction')}
          loading={isSubmitting}
          disabled={isSubmitting}
          onPress={handleSubmit(onSubmit)}
          testID="signup-submit-button"
        />

        <Button
          label={t('auth.goToSignIn')}
          variant="ghost"
          onPress={() => router.push('/sign-in')}
          testID="signup-signin-button"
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
  hint: {
    fontSize: 13,
    lineHeight: 18,
    color: colors.neutral[500],
  },
});
