import { useMutation } from '@tanstack/react-query';
import { api } from '../client';
import { useAuthStore } from '../../store/authStore';
import type { AuthResponse, LoginDto, RegisterDto } from '../../types';

export const useLogin = () =>
  useMutation({
    mutationFn: (dto: LoginDto) => api.post<AuthResponse>('/auth/login', dto).then(r => r.data),
    onSuccess: response => useAuthStore.getState().signIn(response),
  });

export const useRegister = () =>
  useMutation({
    mutationFn: (dto: RegisterDto) => api.post<AuthResponse>('/auth/register', dto).then(r => r.data),
    onSuccess: response => useAuthStore.getState().signIn(response),
  });
