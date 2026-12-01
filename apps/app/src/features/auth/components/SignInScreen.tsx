import { useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, spacing, TextField } from '@nosu/ui';
import { ScreenContainer } from '../../../components/ScreenContainer';
import { completeLoginSession, getApiClient } from '../../../lib/auth/sessionManager';
import { createSignInSchema, type SignInFormValues } from '../schemas/authSchemas';
import {
  parseRetryAfterSeconds,
  translateProblemDetails,
  type TranslatedApiError,
} from '../utils/problemDetails';
import { FormBanner } from './FormBanner';

export function SignInScreen() {
  const { t } = useTranslation();
  const router = useRouter();
  const params = useLocalSearchParams<{ email?: string; notice?: string }>();
  const [apiError, setApiError] = useState<TranslatedApiError | null>(null);

  const initialEmail = typeof params.email === 'string' ? params.email : '';
  const noticeMessage = useMemo(() => {
    if (params.notice === 'registered') {
      return t('auth.signUpSuccessNotice');
    }
    if (params.notice === 'password-reset') {
      return t('auth.resetPasswordSuccessNotice');
    }
    return null;
  }, [params.notice, t]);

  const schema = useMemo(
    () =>
      createSignInSchema({
        invalidEmail: t('auth.validation.invalidEmail'),
        passwordRequired: t('auth.validation.passwordRequired'),
        passwordTooLong: t('auth.validation.passwordTooLong'),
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
      email: initialEmail,
      password: '',
    },
  });

  const onSubmit = async (values: SignInFormValues) => {
    setApiError(null);

    try {
      const client = getApiClient();
      const { data, error, response } = await client.POST('/api/v1/auth/login', {
        body: {
          email: values.email.trim(),
          // Preserva espaços exatamente como digitados para suportar frases-senha (RN-AUTH-02).
          password: values.password,
        },
      });

      if (!response.ok || !data) {
        setApiError(
          translateProblemDetails(t, error, {
            status: response.status,
            retryAfterSeconds: parseRetryAfterSeconds(response),
          }),
        );
        return;
      }

      const hydrated = await completeLoginSession(data);
      if (!hydrated) {
        setApiError(translateProblemDetails(t, undefined, { status: 500 }));
        return;
      }

      router.replace('/');
    } catch {
      setApiError(translateProblemDetails(t, undefined));
    }
  };

  return (
    <ScreenContainer title={t('auth.signInTitle')} subtitle={t('auth.signInSubtitle')}>
      <Card style={styles.formCard}>
        {noticeMessage ? (
          <FormBanner tone="success" summary={noticeMessage} testID="signin-notice-banner" />
        ) : null}

        {apiError ? (
          <FormBanner
            tone="error"
            summary={apiError.summary}
            details={apiError.details}
            testID="signin-error-banner"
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
          disabled={isSubmitting}
          onPress={handleSubmit(onSubmit)}
          testID="signin-submit-button"
        />

        <View style={styles.links}>
          <Button
            label={t('auth.goToForgotPassword')}
            variant="ghost"
            onPress={() => router.push('/forgot-password')}
            testID="signin-forgot-password-button"
          />
          <Button
            label={t('auth.goToSignUp')}
            variant="secondary"
            onPress={() => router.push('/sign-up')}
            testID="signin-signup-button"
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
