import { StyleSheet, Text, View } from 'react-native';
import { colors, radii, spacing } from '@nosu/ui';

export type FormBannerTone = 'error' | 'success' | 'info';

export type FormBannerProps = {
  tone: FormBannerTone;
  summary: string;
  details?: string[];
  testID?: string;
};

export function FormBanner({ tone, summary, details = [], testID }: FormBannerProps) {
  return (
    <View
      accessibilityRole="alert"
      accessibilityLiveRegion="polite"
      testID={testID}
      style={[styles.container, containerToneStyles[tone]]}
    >
      <Text style={[styles.summary, textToneStyles[tone]]}>{summary}</Text>
      {details.map((detail) => (
        <Text key={detail} style={[styles.detail, textToneStyles[tone]]}>
          • {detail}
        </Text>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    borderRadius: radii.md,
    padding: spacing.md,
    gap: spacing.xs,
    borderWidth: 1,
  },
  summary: {
    fontSize: 14,
    fontWeight: '600',
    lineHeight: 20,
  },
  detail: {
    fontSize: 13,
    lineHeight: 18,
  },
});

const containerToneStyles = StyleSheet.create({
  error: {
    backgroundColor: colors.semantic.dangerBg,
    borderColor: colors.semantic.dangerText,
  },
  success: {
    backgroundColor: colors.semantic.successBg,
    borderColor: colors.semantic.successText,
  },
  info: {
    backgroundColor: colors.neutral[100],
    borderColor: colors.neutral[300],
  },
});

const textToneStyles = StyleSheet.create({
  error: { color: colors.semantic.dangerText },
  success: { color: colors.semantic.successText },
  info: { color: colors.neutral[700] },
});
