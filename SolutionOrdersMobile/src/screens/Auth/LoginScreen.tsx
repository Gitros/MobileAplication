import { zodResolver } from '@hookform/resolvers/zod';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import React from 'react';
import { useForm } from 'react-hook-form';
import { ScrollView, StyleSheet, Text, TouchableOpacity } from 'react-native';
import Toast from 'react-native-toast-message';
import { z } from 'zod';
import { getApiErrorMessage } from '../../api/errors';
import { useLogin } from '../../api/hooks/useAuth';
import { FormField } from '../../components/FormField';
import type { AuthStackParamList } from '../../navigation/types';

type Props = NativeStackScreenProps<AuthStackParamList, 'Login'>;

const schema = z.object({
  email: z.string().email('Valid email required'),
  password: z.string().min(1, 'Password required'),
});
type FormData = z.infer<typeof schema>;

export function LoginScreen({ navigation }: Props) {
  const login = useLogin();
  const { control, handleSubmit, formState: { errors } } = useForm<FormData>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  });

  const onSubmit = (values: FormData) =>
    login.mutate(values, {
      onError: error => Toast.show({ type: 'error', text1: 'Sign in failed', text2: getApiErrorMessage(error) }),
    });

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <Text style={styles.title}>Supplement Store</Text>
      <Text style={styles.subtitle}>Sign in to your account</Text>

      <FormField control={control} errors={errors} name="email" label="Email" placeholder="anna@example.com"
        keyboardType="email-address" autoCapitalize="none" autoComplete="email" />
      <FormField control={control} errors={errors} name="password" label="Password" placeholder="••••••••"
        secureTextEntry autoCapitalize="none" autoComplete="password" />

      <TouchableOpacity style={styles.submit} onPress={handleSubmit(onSubmit)} disabled={login.isPending}>
        <Text style={styles.submitText}>{login.isPending ? 'Signing in...' : 'Sign In'}</Text>
      </TouchableOpacity>

      <TouchableOpacity style={styles.link} onPress={() => navigation.navigate('Register')}>
        <Text style={styles.linkText}>No account yet? Create one</Text>
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#f5f5f5' },
  content: { padding: 24, paddingTop: 64 },
  title: { fontSize: 28, fontWeight: '800', color: '#1c1c1e', textAlign: 'center' },
  subtitle: { fontSize: 15, color: '#666', textAlign: 'center', marginTop: 4, marginBottom: 16 },
  submit: { backgroundColor: '#007AFF', padding: 14, borderRadius: 8, alignItems: 'center', marginTop: 24 },
  submitText: { color: '#fff', fontWeight: '700', fontSize: 16 },
  link: { marginTop: 16, alignItems: 'center' },
  linkText: { color: '#007AFF', fontWeight: '600' },
});
