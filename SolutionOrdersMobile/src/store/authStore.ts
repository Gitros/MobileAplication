import { create } from 'zustand';
import { queryClient } from '../api/queryClient';
import { clearSession, loadSession, saveSession } from '../auth/tokenStorage';
import type { AuthResponse, AuthUser } from '../types';

type AuthStatus = 'restoring' | 'signedOut' | 'signedIn';

interface AuthState {
  status: AuthStatus;
  token: string | null;
  user: AuthUser | null;
  restore: () => Promise<void>;
  signIn: (response: AuthResponse) => Promise<void>;
  signOut: () => Promise<void>;
}

export const useAuthStore = create<AuthState>(set => ({
  status: 'restoring',
  token: null,
  user: null,

  restore: async () => {
    const session = await loadSession().catch(() => null);
    set(session
      ? { status: 'signedIn', token: session.token, user: session.user }
      : { status: 'signedOut', token: null, user: null });
  },

  signIn: async ({ token, expiresAt, user }) => {
    await saveSession({ token, expiresAt, user });
    set({ status: 'signedIn', token, user });
  },

  signOut: async () => {
    await clearSession().catch(() => undefined);
    queryClient.clear(); // dane poprzedniego użytkownika nie mogą zostać w cache
    set({ status: 'signedOut', token: null, user: null });
  },
}));

export const useCurrentUser = () => useAuthStore(s => s.user);
export const useIsAdmin = () => useAuthStore(s => s.user?.role === 'Admin');
