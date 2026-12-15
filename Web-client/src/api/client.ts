import axios from 'axios';

// Базовый адрес локального сервера Web API
export const API_BASE_URL = 'http://localhost:5224';

// Экземпляр Axios с предустановленным базовым URL и таймаутом 10 секунд
export const api = axios.create({
  baseURL: API_BASE_URL,
  timeout: 10000,
});

// Перехватчик исходящих запросов: автоматически подставляет JWT-токен из localStorage в заголовок Authorization
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('toir_token');
  if (token && token !== 'undefined' && token !== 'null') {
    config.headers.set('Authorization', `Bearer ${token}`);
  }
  return config;
});

// Перехватчик ответов: обработка истечения сессии (401) и превышения лимита запросов (429)
api.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error.response?.status;
    if (status === 401) {
      // Очистка устаревших данных авторизации и оповещение приложения о выходе
      localStorage.removeItem('toir_token');
      localStorage.removeItem('toir_user');
      window.dispatchEvent(new Event('auth-expired'));
    } else if (status === 429) {
      alert('Превышен лимит запросов (100 в минуту). Подождите немного.');
    }
    return Promise.reject(error);
  }
);
