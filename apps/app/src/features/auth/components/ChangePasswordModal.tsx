import { useMemo, useState } from 'react';
import { Modal, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useTranslation } from 'react-i18next';
import { Button, Card, colors, spacing, TextField } from '@nosu/ui';
import { getApiClient } from '../../../lib/auth/sessionManager';
import { useSessionStore } from '../../../stores/useSessionStore';
import { createChangePasswordSchema, type ChangePasswordFormValues } from '../schemas/authSchemas';
import {
  parseRetryAfterSeconds,
  translateProblemDetails,
  type TranslatedApiError,
} from '../utils/problemDetails';
import { FormBanner } from './FormBanner';

export type ChangePasswordModalProps = {
  visible: boolean;
  onClose: () => void;
  onSuccess?: () => void;
};

export function ChangePasswordModal({ visible, onClose, onSuccess }: ChangePasswordModalProps) {
  const { t } = useTranslation();
  const [apiError, setApiError] = useState<TranslatedApiError | null>(null);

  const schema = useMemo(
    () =>
      createChangePasswordSchema({
        currentPasswordRequired: t('auth.validation.currentPasswordRequired'),
        tooShort: t('auth.validation.passwordTooShort'),
        tooLong: t('auth.validation.passwordTooLong'),
        missingUppercase: t('auth.validation.passwordMissingUppercase'),
        missingLowercase: t('auth.validation.passwordMissingLowercase'),
        missingDigit: t('auth.validation.passwordMissingDigit'),
        missingSpecialCharacter: t('auth.validation.passwordMissingSpecial'),
        invalidCharacters: t('auth.validation.passwordInvalidCharacters'),
        confirmPasswordMismatch: t('auth.validation.confirmPasswordMismatch'),
        sameAsCurrent: t('auth.errors.passwordSameAsCurrent'),
      }),
    [t],
  );

  const {
    control,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      currentPassword: '',
      newPassword: '',
      confirmPassword: '',
    },
  });

  const handleClose = () => {
    setApiError(null);
    reset();
    onClose();
  };

  const onSubmit = async (values: ChangePasswordFormValues) => {
    setApiError(null);

    try {
      const client = getApiClient();
      const { error, response } = await client.POST('/api/v1/auth/change-password', {
        body: {
          currentPassword: values.currentPassword,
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

      useSessionStore.getState().recordEvent({
        type: 'auth.password_changed',
        status: 'success',
        detail: 'otherSessionsRevoked=true; currentSessionKept=true',
      });

      reset();
      onSuccess?.();
      onClose();
    } catch {
      setApiError(translateProblemDetails(t, undefined));
    }
  };

  return (
    <Modal
      visible={visible}
      animationType="fade"
      transparent
      onRequestClose={handleClose}
      testID="change-password-modal"
    >
      <View style={styles.backdrop}>
        <ScrollView
          contentContainerStyle={styles.scrollContent}
          keyboardShouldPersistTaps="handled"
        >
          <Card style={styles.modalCard}>
            <View style={styles.header}>
              <Text accessibilityRole="header" style={styles.title}>
                {t('auth.changePasswordTitle')}
              </Text>
              <Text style={styles.subtitle}>{t('auth.changePasswordSubtitle')}</Text>
            </View>

            {apiError ? (
              <FormBanner
                tone="error"
                summary={apiError.summary}
                details={apiError.details}
                testID="change-password-error-banner"
              />
            ) : null}

            <Controller
              control={control}
              name="currentPassword"
              render={({ field: { onChange, value } }) => (
                <TextField
                  label={t('auth.currentPasswordLabel')}
                  placeholder={t('auth.currentPasswordPlaceholder')}
                  secureTextEntry
                  autoComplete="current-password"
                  value={value}
                  onChangeText={onChange}
                  errorMessage={errors.currentPassword?.message}
                  testID="change-password-current-input"
                />
              )}
            />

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
                  testID="change-password-new-input"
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
                  testID="change-password-confirm-input"
                />
              )}
            />

            <Text style={styles.hint}>{t('auth.passwordHint')}</Text>

            <View style={styles.actions}>
              <Button
                label={t('auth.changePasswordAction')}
                loading={isSubmitting}
                disabled={isSubmitting}
                onPress={handleSubmit(onSubmit)}
                testID="change-password-submit-button"
              />
              <Button
                label={t('auth.cancelAction')}
                variant="secondary"
                disabled={isSubmitting}
                onPress={handleClose}
                testID="change-password-cancel-button"
              />
            </View>
          </Card>
        </ScrollView>
      </View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    backgroundColor: 'rgba(28, 25, 23, 0.55)',
    justifyContent: 'center',
  },
  scrollContent: {
    flexGrow: 1,
    justifyContent: 'center',
    alignItems: 'center',
    padding: spacing.lg,
  },
  modalCard: {
    width: '100%',
    maxWidth: 480,
    gap: spacing.md,
  },
  header: {
    gap: spacing.xs,
  },
  title: {
    fontSize: 20,
    fontWeight: '700',
    color: colors.neutral[900],
  },
  subtitle: {
    fontSize: 14,
    lineHeight: 20,
    color: colors.neutral[700],
  },
  hint: {
    fontSize: 12,
    lineHeight: 18,
    color: colors.neutral[500],
  },
  actions: {
    gap: spacing.sm,
    marginTop: spacing.xs,
  },
});
