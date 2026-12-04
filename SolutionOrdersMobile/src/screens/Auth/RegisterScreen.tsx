import { zodResolver } from '@hookform/resolvers/zod';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import React from 'react';
import { useForm } from 'react-hook-form';
import { ScrollView, StyleSheet, Text, TouchableOpacity } from 'react-native';
import Toast from 'react-native-toast-message';
import { z } from 'zod';
import { getApiErrorMessage } from '../../api/errors';
import { useRegister } from '../../api/hooks/useAuth';
import { FormField } from '../../components/FormField';
import type { AuthStackParamList } from '../../navigation/types';

type Props = NativeStackScreenProps<AuthStackParamList, 'Register'>;

// Te same reguły hasła co w API (RegisterCommandValidator).
const schema = z.object({
  firstName: z.string().min(1, 'First name required').max(100),
  lastName: z.string().min(1, 'Last name required').max(100),
  email: z.string().email('Valid email required'),
  phone: z.string().max(20).optional(),
  password: z.string()
    .min(8, 'At least 8 characters')
    .regex(/[A-Za-z]/, 'Must contain a letter')
    .regex(/[0-9]/, 'Must contain a digit'),
  confirmPassword: z.string(),
}).refine(v => v.password === v.confirmPassword, { message: 'Passwords do not match', path: ['confirmPassword'] });
type FormData = z.infer<typeof schema>;

export function RegisterScreen({ navigation }: Props) {
  const register = useRegister();
  const { control, handleSubmit, formState: { errors } } = useForm<FormData>({
    resolver: zodResolver(schema),
    defaultValues: { firstName: '', lastName: '', email: '', phone: '', password: '', confirmPassword: '' },
  });

  const onSubmit = ({ confirmPassword: _confirm, phone, ...values }: FormData) =>
    register.mutate({ ...values, phone: phone || undefined }, {
      onSuccess: () => Toast.show({ type: 'success', text1: 'Account created' }),
      onError: error => Toast.show({ type: 'error', text1: 'Registration failed', text2: getApiErrorMessage(error) }),
    });

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormField control={control} errors={errors} name="firstName" label="First Name *" placeholder="Anna" />
      <FormField control={control} errors={errors} name="lastName" label="Last Name *" placeholder="Smith" />
      <FormField control={control} errors={errors} name="email" label="Email *" placeholder="anna@example.com"
        keyboardType="email-address" autoCapitalize="none" autoComplete="email" />
      <FormField control={control} errors={errors} name="phone" label="Phone" placeholder="+48 123 456 789" keyboardType="phone-pad" />
      <FormField control={control} errors={errors} name="password" label="Password *" secureTextEntry autoCapitalize="none" />
      <FormField control={control} errors={errors} name="confirmPassword" label="Confirm Password *" secureTextEntry autoCapitalize="none" />

      <TouchableOpacity style={styles.submit} onPress={handleSubmit(onSubmit)} disabled={register.isPending}>
        <Text style={styles.submitText}>{register.isPending ? 'Creating account...' : 'Create Account'}</Text>
      </TouchableOpacity>

      <TouchableOpacity style={styles.link} onPress={() => navigation.goBack()}>
        <Text style={styles.linkText}>Already have an account? Sign in</Text>
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#f5f5f5' },
  content: { padding: 16 },
  submit: { backgroundColor: '#007AFF', padding: 14, borderRadius: 8, alignItems: 'center', marginTop: 24 },
  submitText: { color: '#fff', fontWeight: '700', fontSize: 16 },
  link: { marginTop: 16, alignItems: 'center', paddingBottom: 24 },
  linkText: { color: '#007AFF', fontWeight: '600' },
});
