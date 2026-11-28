import { StyleSheet, Text, View } from 'react-native';
import { colors, radii, spacing } from './tokens';

export type BadgeTone = 'neutral' | 'success' | 'warning' | 'danger';

export type BadgeProps = {
  label: string;
  tone?: BadgeTone;
};

export function Badge({ label, tone = 'neutral' }: BadgeProps) {
  return (
    <View style={[styles.container, containerTones[tone]]} accessibilityRole="text">
      <Text style={[styles.label, labelTones[tone]]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    alignSelf: 'flex-start',
    paddingHorizontal: spacing.sm,
    paddingVertical: spacing.xs,
    borderRadius: radii.full,
  },
  label: {
    fontSize: 12,
    fontWeight: '600',
  },
});

const containerTones = StyleSheet.create({
  neutral: { backgroundColor: colors.neutral[100] },
  success: { backgroundColor: colors.semantic.successBg },
  warning: { backgroundColor: colors.semantic.warningBg },
  danger: { backgroundColor: colors.semantic.dangerBg },
});

const labelTones = StyleSheet.create({
  neutral: { color: colors.neutral[700] },
  success: { color: colors.semantic.successText },
  warning: { color: colors.semantic.warningText },
  danger: { color: colors.semantic.dangerText },
});
