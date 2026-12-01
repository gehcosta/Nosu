import { useEffect, useMemo, useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, colors, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { getApiClient } from '../../../lib/auth/sessionManager';
import { createResetPasswordSchema, type ResetPasswordFormValues } from '../schemas/authSchemas';
import {
  parseRetryAfterSeconds,
  translateProblemDetails,
  type TranslatedApiError,
} from '../utils/problemDetails';
import { FormBanner } from './FormBanner';

export function ResetPasswordScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const params = useLocalSearchParams<{ token?: string }>();
  const rawUrlToken = typeof params.token === 'string' ? params.token.trim() : '';
  const [resetToken, setResetToken] = useState<string>(rawUrlToken);
  const [apiError, setApiError] = useState<TranslatedApiError | null>(null);

  const effectiveToken = resetToken || rawUrlToken;
  const hasToken = effectiveToken.length > 0;

  useEffect(() => {
    if (!rawUrlToken) {
      return;
    }

    // Remove imediatamente o token da barra de endereço/histórico no navegador web.
    if (typeof window !== 'undefined' && typeof window.history?.replaceState === 'function') {
      const cleanUrl = `${window.location.pathname}`;
      window.history.replaceState({}, '', cleanUrl);
    }
    if (typeof router.setParams === 'function') {
      router.setParams({ token: undefined });
    }
  }, [rawUrlToken, router]);

  const schema = useMemo(
    () =>
      createResetPasswordSchema({
        tooShort: t('auth.validation.passwordTooShort'),
        tooLong: t('auth.validation.passwordTooLong'),
        missingUppercase: t('auth.validation.passwordMissingUppercase'),
        missingLowercase: t('auth.validation.passwordMissingLowercase'),
        missingDigit: t('auth.validation.passwordMissingDigit'),
        missingSpecialCharacter: t('auth.validation.passwordMissingSpecial'),
        invalidCharacters: t('auth.validation.passwordInvalidCharacters'),
        confirmPasswordMismatch: t('auth.validation.confirmPasswordMismatch'),
      }),
    [t],
  );

  const {
    control,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<ResetPasswordFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      newPassword: '',
      confirmPassword: '',
    },
  });

  const onSubmit = async (values: ResetPasswordFormValues) => {
    setApiError(null);
    const token = effectiveToken;

    if (!token) {
      return;
    }

    try {
      const client = getApiClient();
      const { error, response } = await client.POST('/api/v1/auth/reset-password', {
        body: {
          token,
          // Preserva espaços simples sem trim (RN-AUTH-02).
          newPassword: values.newPassword,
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

      setResetToken('');
      router.replace({
        pathname: '/sign-in',
        params: { notice: 'password-reset' },
      });
    } catch {
      setApiError(translateProblemDetails(t, undefined));
    }
  };

  return (
    <ScreenContainer
      title={t('auth.resetPasswordTitle')}
      subtitle={t('auth.resetPasswordSubtitle')}
    >
      <Card style={styles.formCard}>
        {!hasToken ? (
          <FormBanner
            tone="error"
            summary={t('auth.resetPasswordMissingToken')}
            testID="reset-missing-token-banner"
          />
        ) : null}

        {apiError ? (
          <FormBanner
            tone="error"
            summary={apiError.summary}
            details={apiError.details}
            testID="reset-error-banner"
          />
        ) : null}

        <Controller
          control={control}
          name="newPassword"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.newPasswordLabel')}
              placeholder={t('auth.newPasswordPlaceholder')}
              secureTextEntry
              autoComplete="new-password"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.newPassword?.message}
              testID="reset-password-input"
            />
          )}
        />

        <Controller
          control={control}
          name="confirmPassword"
          render={({ field: { onChange, value } }) => (
            <TextField
              label={t('auth.confirmPasswordLabel')}
              placeholder={t('auth.confirmPasswordPlaceholder')}
              secureTextEntry
              autoComplete="new-password"
              value={value}
              onChangeText={onChange}
              errorMessage={errors.confirmPassword?.message}
              testID="reset-confirm-password-input"
            />
          )}
        />

        <Text style={styles.hint}>{t('auth.passwordHint')}</Text>

        <Button
          label={t('auth.resetPasswordAction')}
          loading={isSubmitting}
          disabled={isSubmitting || !hasToken}
          onPress={handleSubmit(onSubmit)}
          testID="reset-submit-button"
        />

        <Button
          label={t('auth.backToSignIn')}
          variant="ghost"
          onPress={() => router.replace('/sign-in')}
          testID="reset-back-signin-button"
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
