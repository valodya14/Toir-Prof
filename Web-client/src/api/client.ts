import axios from 'axios';

export const API_BASE_URL = 'http://localhost:5224';

export const api = axios.create({
  baseURL: API_BASE_URL,
  timeout: 10000,
});

// Утилита отправки глобального toast-уведомления в UI
export function emitToast(type: 'success' | 'error' | 'warning' | 'info', message: string) {
  window.dispatchEvent(new CustomEvent('app-toast', { detail: { type, message } }));
}

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('toir_token');
  if (token && token !== 'undefined' && token !== 'null') {
    config.headers.set('Authorization', `Bearer ${token}`);
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error.response?.status;
    const serverMsg = error.response?.data?.message;

    // Подробное логирование ошибки в консоль для отладки с контекстом запроса
    console.error('[API Error]', {
      url: error.config?.url,
      method: error.config?.method?.toUpperCase(),
      status,
      message: serverMsg || error.message,
      data: error.response?.data,
    });

    if (status === 401) {
      localStorage.removeItem('toir_token');
      localStorage.removeItem('toir_user');
      window.dispatchEvent(new Event('auth-expired'));
      emitToast('error', 'Сессия истекла. Выполните вход заново.');
    } else if (status === 400) {
      emitToast('warning', serverMsg || 'Ошибка валидации данных (400). Проверьте заполнение полей.');
    } else if (status === 403) {
      emitToast('error', serverMsg || 'Доступ запрещён (403). Недостаточно прав.');
    } else if (status === 404) {
      emitToast('warning', serverMsg || 'Запрашиваемый ресурс не найден (404).');
    } else if (status === 409) {
      emitToast('warning', serverMsg || 'Конфликт данных (409): запись уже существует или занята.');
    } else if (status === 429) {
      emitToast('warning', 'Превышен лимит запросов (429). Подождите немного.');
    } else if (status >= 500) {
      emitToast('error', serverMsg || 'Внутренняя ошибка сервера (500).');
    } else if (!error.response) {
      emitToast('error', 'Нет соединения с сервером API.');
    }

    return Promise.reject(error);
  }
);
