import axios from 'axios';

interface ApiErrorBody {
  message?: string;
  errors?: { propertyName: string; errorMessage: string }[] | null;
}

/** Zwraca czytelny komunikat z odpowiedzi API (np. brak towaru, niedozwolona zmiana statusu). */
export function getApiErrorMessage(error: unknown, fallback = 'Something went wrong'): string {
  if (axios.isAxiosError<ApiErrorBody>(error)) {
    const body = error.response?.data;
    const firstValidationError = body?.errors?.[0]?.errorMessage;
    return firstValidationError ?? body?.message ?? fallback;
  }
  return fallback;
}
