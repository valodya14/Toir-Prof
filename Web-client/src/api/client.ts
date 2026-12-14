import axios from 'axios';

export const API_BASE_URL = 'http://localhost:5224';

export const api = axios.create({
  baseURL: API_BASE_URL,
  timeout: 10000,
});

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
    if (status === 401) {
      localStorage.removeItem('toir_token');
      localStorage.removeItem('toir_user');
      window.dispatchEvent(new Event('auth-expired'));
    } else if (status === 429) {
      alert('Превышен лимит запросов (100 в минуту). Подождите немного.');
    }
    return Promise.reject(error);
  }
);
