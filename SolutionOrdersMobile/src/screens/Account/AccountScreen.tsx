import { NativeStackScreenProps } from '@react-navigation/native-stack';
import React from 'react';
import { ScrollView, StyleSheet, Text, TouchableOpacity, View } from 'react-native';
import type { AccountStackParamList } from '../../navigation/types';
import { useAuthStore } from '../../store/authStore';

type Props = NativeStackScreenProps<AccountStackParamList, 'AccountHome'>;

export function AccountScreen({ navigation }: Props) {
  const user = useAuthStore(s => s.user);
  const signOut = useAuthStore(s => s.signOut);

  if (!user) {
    return null;
  }

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      <View style={styles.card}>
        <Text style={styles.name}>{user.fullName ?? 'Administrator'}</Text>
        <Text style={styles.email}>{user.email}</Text>
        <View style={styles.roleBadge}>
          <Text style={styles.roleText}>{user.role}</Text>
        </View>
      </View>

      {user.customerId !== null && (
        <TouchableOpacity style={styles.row} onPress={() => navigation.navigate('AddressList', { customerId: user.customerId! })}>
          <Text style={styles.rowText}>My addresses</Text>
          <Text style={styles.chevron}>›</Text>
        </TouchableOpacity>
      )}

      <TouchableOpacity style={styles.signOut} onPress={signOut}>
        <Text style={styles.signOutText}>Sign Out</Text>
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: '#f5f5f5' },
  content: { padding: 16 },
  card: { backgroundColor: '#fff', borderRadius: 12, padding: 20, alignItems: 'center', marginBottom: 16 },
  name: { fontSize: 20, fontWeight: '700', color: '#1c1c1e' },
  email: { fontSize: 14, color: '#666', marginTop: 4 },
  roleBadge: { marginTop: 10, backgroundColor: '#E5F0FF', paddingHorizontal: 12, paddingVertical: 4, borderRadius: 12 },
  roleText: { color: '#007AFF', fontWeight: '700', fontSize: 12 },
  row: { backgroundColor: '#fff', borderRadius: 12, padding: 16, flexDirection: 'row', justifyContent: 'space-between', marginBottom: 12 },
  rowText: { fontSize: 16, fontWeight: '600' },
  chevron: { fontSize: 20, color: '#999' },
  signOut: { backgroundColor: '#fff', borderRadius: 12, padding: 16, alignItems: 'center', marginTop: 12 },
  signOutText: { color: '#FF3B30', fontWeight: '700', fontSize: 16 },
});
