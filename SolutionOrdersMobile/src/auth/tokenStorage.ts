import * as Keychain from 'react-native-keychain';
import type { AuthUser } from '../types';

/**
 * Sesja (token JWT + dane użytkownika) w bezpiecznym magazynie systemu:
 * Keychain na iOS, Keystore na Androidzie. Nigdy w AsyncStorage.
 */
const SERVICE = 'supplement-store.session';

export interface StoredSession {
  token: string;
  expiresAt: string;
  user: AuthUser;
}

export async function saveSession(session: StoredSession): Promise<void> {
  await Keychain.setGenericPassword('session', JSON.stringify(session), {
    service: SERVICE,
    accessible: Keychain.ACCESSIBLE.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
  });
}

/** Zwraca zapisaną sesję albo null, jeśli jej nie ma, jest uszkodzona lub token wygasł. */
export async function loadSession(): Promise<StoredSession | null> {
  const credentials = await Keychain.getGenericPassword({ service: SERVICE });
  if (!credentials) {
    return null;
  }
  try {
    const session = JSON.parse(credentials.password) as StoredSession;
    if (new Date(session.expiresAt).getTime() <= Date.now()) {
      await clearSession();
      return null;
    }
    return session;
  } catch {
    await clearSession();
    return null;
  }
}

export async function clearSession(): Promise<void> {
  await Keychain.resetGenericPassword({ service: SERVICE });
}
