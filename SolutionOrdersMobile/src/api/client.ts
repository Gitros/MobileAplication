import axios from 'axios';
import Toast from 'react-native-toast-message';
import { useAuthStore } from '../store/authStore';

export const api = axios.create({
  baseURL: 'http://192.168.100.107:8080/api',
  timeout: 10000,
  headers: { 'Content-Type': 'application/json' },
});

// Dokleja token JWT do każdego żądania.
api.interceptors.request.use(config => {
  const token = useAuthStore.getState().token;
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// 401 przy zalogowanym użytkowniku oznacza wygasły albo unieważniony token: wylogowujemy i wracamy do ekranu logowania.
api.interceptors.response.use(
  response => response,
  async error => {
    const { token, signOut } = useAuthStore.getState();
    if (axios.isAxiosError(error) && error.response?.status === 401 && token) {
      await signOut();
      Toast.show({ type: 'info', text1: 'Session expired', text2: 'Please sign in again.' });
    }
    return Promise.reject(error);
  },
);
