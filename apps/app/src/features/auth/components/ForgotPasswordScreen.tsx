import { useMemo, useState } from 'react';
import { StyleSheet } from 'react-native';
import { useRouter } from 'expo-router';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { getApiClient } from '../../../lib/auth/sessionManager';
import { createForgotPasswordSchema, type ForgotPasswordFormValues } from '../schemas/authSchemas';
import {
  parseRetryAfterSeconds,
  translateProblemDetails,
  type TranslatedApiError,
} from '../utils/problemDetails';
import { FormBanner } from './FormBanner';

export function ForgotPasswordScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const [apiError, setApiError] = useState<TranslatedApiError | null>(null);
  const [submitted, setSubmitted] = useState(false);

  const schema = useMemo(
    () =>
      createForgotPasswordSchema({
        invalidEmail: t('auth.validation.invalidEmail'),
      }),
    [t],
  );

  const {
    control,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<ForgotPasswordFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: '',
    },
  });

  const onSubmit = async (values: ForgotPasswordFormValues) => {
    setApiError(null);

    try {
      const client = getApiClient();
      const { error, response } = await client.POST('/api/v1/auth/forgot-password', {
        body: {
          email: values.email.trim(),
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

      setSubmitted(true);
    } catch {
      setApiError(translateProblemDetails(t, undefined));
    }
  };

  return (
    <ScreenContainer
      title={t('auth.forgotPasswordTitle')}
      subtitle={t('auth.forgotPasswordSubtitle')}
    >
      <Card style={styles.formCard}>
        {submitted ? (
          <FormBanner
            tone="success"
            summary={t('auth.forgotPasswordSuccessNotice')}
            testID="forgot-success-banner"
          />
        ) : null}

        {apiError ? (
          <FormBanner
            tone="error"
            summary={apiError.summary}
            details={apiError.details}
            testID="forgot-error-banner"
          />
        ) : null}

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
              testID="forgot-email-input"
            />
          )}
        />

        <Button
          label={t('auth.sendRecoveryAction')}
          loading={isSubmitting}
          disabled={isSubmitting}
          onPress={handleSubmit(onSubmit)}
          testID="forgot-submit-button"
        />

        <Button
          label={t('auth.goToSignIn')}
          variant="ghost"
          onPress={() => router.push('/sign-in')}
          testID="forgot-back-signin-button"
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
