import React, { useEffect, useRef, useState } from 'react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { api } from './api/client';
import { exportElementToPng, exportRowsToCsv } from './utils/exportUtils';

// Структура сохраненного пользовательского шаблона фильтров
interface FilterPreset {
  name: string;
  workshopId: string;
  period: string;
}

// Палитра цветов для сегментов круговой диаграммы
const COLORS = ['#2563eb', '#dc2626', '#eab308', '#16a34a', '#8b5cf6'];

// Интервалы повторных попыток подключения при сбое связи с API (в миллисекундах)
const RECONNECT_DELAYS =[1000, 2000, 5000, 10000];

/**
 * Главный компонент веб-портала руководителя ИС «ТОиР-Проф».
 */
export function App() {
  // Состояние авторизации (токен и данные профиля восстанавливаются из localStorage)
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('toir_token'));
  const [user, setUser] = useState<any>(() => {
    const saved = localStorage.getItem('toir_user');
    return saved ? JSON.parse(saved) : null;
  });
  const [email, setEmail] = useState('gromov@pmz.ru');
  const [password, setPassword] = useState('Password123!');
  const [authError, setAuthError] = useState('');

  // Статус соединения с сервером и счетчик шагов переподключения
  const [isConnected, setIsConnected] = useState(true);
  const retryStepRef = useRef(0);

  // Состояние фильтров и сохраненных шаблонов (пресетов) в localStorage
  const [workshopId, setWorkshopId] = useState('');
  const [period, setPeriod] = useState('month');
  const [presetName, setPresetName] = useState('');
  const [presets, setPresets] = useState<FilterPreset[]>(() => {
    const saved = localStorage.getItem('toir_filter_presets');
    return saved ? JSON.parse(saved) : [];
  });

  // Данные аналитики: сводка KPI, наборы для графиков и динамика простоев
  const [summary, setSummary] = useState<any>(null);
  const [charts, setCharts] = useState<any>(null);
  const [dynamics, setDynamics] = useState<any>(null);
  const [exportStatus, setExportStatus] = useState('');

  // Подписка на глобальное событие истечения срока действия JWT-токена (401 Unauthorized)
  useEffect(() => {
    const onExpired = () => setToken(null);
    window.addEventListener('auth-expired', onExpired);
    return () => window.removeEventListener('auth-expired', onExpired);
  }, []);

  // Периодический опрос API каждые 15 секунд с экспоненциальной задержкой при потере связи
  useEffect(() => {
    if (!token) return;

    let timerId: number;
    let isMounted = true;

    const loadData = async () => {
      try {
        const params = { workshop_id: workshopId || undefined, period };
        // Параллельная загрузка сводки, данных для графиков и динамики простоев
        const [sumRes, chartsRes, dynRes] = await Promise.all([
          api.get('/api/analytics/dashboard-summary'),
          api.get('/api/analytics/charts', { params }),
          api.get('/api/analytics/downtime-dynamics'),
        ]);

        if (!isMounted) return;
        setSummary(sumRes.data.data);
        setCharts(chartsRes.data.data);
        setDynamics(dynRes.data.data);
        setIsConnected(true);
        retryStepRef.current = 0;

        // Планирование следующего штатного обновления через 15 секунд
        timerId = window.setTimeout(loadData, 15000);
      } catch {
        if (!isMounted) return;
        setIsConnected(false);
        // Выбор интервала переподключения из массива RECONNECT_DELAYS
        const delay = RECONNECT_DELAYS[Math.min(retryStepRef.current, RECONNECT_DELAYS.length - 1)];
        retryStepRef.current += 1;
        timerId = window.setTimeout(loadData, delay);
      }
    };

    loadData();
    return () => {
      isMounted = false;
      clearTimeout(timerId);
    };
  }, [token, workshopId, period]);

  // Отправка формы входа и сохранение JWT-токена в localStorage
  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setAuthError('');
    try {
      const res = await api.post('/api/auth/login', { email, password });
      const data = res.data.data;
      const accessToken = data.access_token || data.accessToken;
      localStorage.setItem('toir_token', accessToken);
      localStorage.setItem('toir_user', JSON.stringify(data.user));
      setToken(accessToken);
      setUser(data.user);
    } catch (err: any) {
      setAuthError(err.response?.data?.message || 'Ошибка входа в систему');
    }
  };

  // Выход из учетной записи и очистка localStorage
  const handleLogout = () => {
    localStorage.removeItem('toir_token');
    localStorage.removeItem('toir_user');
    setToken(null);
    setUser(null);
  };

  // Сохранение текущей комбинации цеха и периода как быстрого шаблона
  const savePreset = () => {
    if (!presetName.trim()) return;
    const updated = [...presets, { name: presetName.trim(), workshopId, period }];
    setPresets(updated);
    localStorage.setItem('toir_filter_presets', JSON.stringify(updated));
    setPresetName('');
  };

  // Применение выбранного шаблона фильтров
  const applyPreset = (p: FilterPreset) => {
    setWorkshopId(p.workshopId);
    setPeriod(p.period);
  };

  // Сброс фильтров к значениям по умолчанию (все цеха, за месяц)
  const resetFilters = () => {
    setWorkshopId('');
    setPeriod('month');
  };

  // Запрос на генерацию PDF-отчета на сервере и открытие одноразовой ссылки (действует 15 сек)
  const handleExportPdf = async () => {
    setExportStatus('Формирование PDF...');
    try {
      const res = await api.post('/api/reports/export', {
        reportType: 'Сводный аналитический отчёт ТОиР',
        workshopId: workshopId ? Number(workshopId) : null,
        dateFrom: new Date(Date.now() - 30 * 86400000).toISOString(),
        dateTo: new Date().toISOString(),
      });
      const url = res.data.data.download_url;
      window.open(url, '_blank');
      setExportStatus('PDF сформирован! Временная ссылка активна ровно 15 секунд.');
    } catch {
      setExportStatus('Ошибка генерации PDF');
    }
  };
  // Отображение формы авторизации, если пользователь не вошел в систему
  if (!token) {
    return (
      <div style={{ display: 'flex', height: '100vh', alignItems: 'center', justifyContent: 'center', background: '#f1f5f9', fontFamily: 'sans-serif' }}>
        <form onSubmit={handleLogin} style={{ background: '#fff', padding: 32, borderRadius: 10, width: 360, boxShadow: '0 4px 20px rgba(0,0,0,0.08)' }}>
          <h2 style={{ marginTop: 0, textAlign: 'center' }}>ИС «ТОиР-Проф» (Web)</h2>
          <p style={{ color: '#64748b', textAlign: 'center', fontSize: 14 }}>Аналитический портал руководителя</p>
          <div style={{ marginBottom: 12 }}>
            <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>Email</label>
            <input value={email} onChange={(e) => setEmail(e.target.value)} style={{ width: '100%', padding: 8, boxSizing: 'border-box' }} />
          </div>
          <div style={{ marginBottom: 16 }}>
            <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>Пароль</label>
            <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} style={{ width: '100%', padding: 8, boxSizing: 'border-box' }} />
          </div>
          <button type="submit" style={{ width: '100%', padding: 10, background: '#2563eb', color: '#fff', border: 'none', borderRadius: 6, fontWeight: 600, cursor: 'pointer' }}>
            Войти
          </button>
          {authError && <p style={{ color: '#dc2626', marginTop: 12, fontSize: 14 }}>{authError}</p>}
        </form>
      </div>
    );
  }

  return (
    <div style={{ fontFamily: 'sans-serif', background: '#f8fafc', minHeight: '100vh', color: '#0f172a' }}>
      {/* Верхняя шапка портала с индикатором соединения с API и кнопкой выхода */}
      <header style={{ background: '#1e293b', color: '#fff', padding: '12px 24px', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
          <strong style={{ fontSize: 18 }}>ИС «ТОиР-Проф» — Аналитика</strong>
          <span
            style={{
              padding: '4px 10px',
              borderRadius: 12,
              fontSize: 12,
              fontWeight: 600,
              background: isConnected ? '#16a34a' : '#dc2626',
            }}
          >
            {isConnected ? '● Соединение активно' : '● Переподключение (1-10с)...'}
          </span>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
          <span style={{ fontSize: 14 }}>{user?.full_name} ({user?.role_name})</span>
          <button onClick={handleLogout} style={{ background: '#dc2626', color: '#fff', border: 'none', padding: '6px 12px', borderRadius: 6, cursor: 'pointer' }}>
            Выйти
          </button>
        </div>
      </header>

      <main style={{ maxWidth: 1280, margin: '0 auto', padding: 24 }}>
        {/* Панель фильтрации по цеху/периоду и управления быстрыми шаблонами */}
        <section style={{ background: '#fff', padding: 16, borderRadius: 8, marginBottom: 20, display: 'flex', flexWrap: 'wrap', gap: 12, alignItems: 'center', boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <select value={workshopId} onChange={(e) => setWorkshopId(e.target.value)} style={{ padding: 8 }}>
            <option value="">Все цеха предприятия</option>
            <option value="1">Механосборочный цех (МСЦ)</option>
            <option value="2">Сварочно-термический цех (СТЦ)</option>
            <option value="3">Электротехнический цех (ЭТЦ)</option>
          </select>

          <select value={period} onChange={(e) => setPeriod(e.target.value)} style={{ padding: 8 }}>
            <option value="day">За день</option>
            <option value="week">За неделю</option>
            <option value="month">За месяц</option>
          </select>

          <button onClick={resetFilters} style={{ padding: '8px 12px', cursor: 'pointer' }}>Сбросить фильтры</button>

          <div style={{ borderLeft: '1px solid #e2e8f0', paddingLeft: 12, display: 'flex', gap: 8 }}>
            <input placeholder="Имя шаблона..." value={presetName} onChange={(e) => setPresetName(e.target.value)} style={{ padding: 7 }} />
            <button onClick={savePreset} style={{ padding: '8px 12px', background: '#0f172a', color: '#fff', border: 'none', borderRadius: 4, cursor: 'pointer' }}>
              Сохранить шаблон
            </button>
          </div>

          {presets.map((p, idx) => (
            <button key={idx} onClick={() => applyPreset(p)} style={{ padding: '6px 10px', background: '#e0f2fe', border: '1px solid #7dd3fc', borderRadius: 4, cursor: 'pointer', fontSize: 13 }}>
              ★ {p.name}
            </button>
          ))}
        </section>

        {/* Панель кнопок экспорта данных (PNG, CSV, PDF) */}
        <section style={{ marginBottom: 20, display: 'flex', flexWrap: 'wrap', gap: 12, alignItems: 'center' }}>
          <button
            onClick={() => exportElementToPng('analytics-dashboard')}
            style={{ padding: '8px 14px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}
          >
            Экспорт графиков в PNG
          </button>

          <button
            onClick={() => exportRowsToCsv(dynamics?.top_equipment_downtime || [], 'downtime_report.csv')}
            style={{ padding: '8px 14px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}
          >
            Экспорт данных в CSV
          </button>

          <button
            onClick={handleExportPdf}
            style={{ padding: '8px 14px', background: '#dc2626', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}
          >
            Сформировать PDF (ссылка 15 сек)
          </button>

          {exportStatus && (
            <span style={{ fontSize: 13, color: '#2563eb', fontWeight: 600 }}>{exportStatus}</span>
          )}
        </section>

        {/* Контейнер аналитической панели (захватывается при экспорте в PNG) */}
        <div id="analytics-dashboard">
          {/* Карточки ключевых показателей эффективности (KPI) */}
          {summary && (
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(5, 1fr)', gap: 16, marginBottom: 24 }}>
              <KpiCard title="Всего оборудования" value={summary.total_equipment} color="#eff6ff" />
              <KpiCard title="В ремонте сейчас" value={summary.in_repair_equipment} color="#fef2f2" />
              <KpiCard title="Активные заявки" value={summary.active_orders} color="#fefce8" />
              <KpiCard title="Просрочено заявок" value={summary.overdue_orders} color="#fff1f2" />
              <KpiCard title="Выполнение ТО (%)" value={`${summary.mro_completion_percent}%`} color="#f0fdf4" />
            </div>
          )}

          {/* Сетка графиков и сводных таблиц */}
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 20 }}>
            {/* Круговая диаграмма: распределение оборудования по статусам */}
            <div style={{ background: '#fff', padding: 20, borderRadius: 8, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
              <h3 style={{ marginTop: 0 }}>Распределение оборудования по статусам</h3>
              <ResponsiveContainer width="100%" height={260}>
                <PieChart>
                  <Pie data={charts?.equipment_by_status || []} dataKey="count" nameKey="status" cx="50%" cy="50%" outerRadius={90} label>
                    {(charts?.equipment_by_status || []).map((_: any, index: number) => (
                      <Cell key={index} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            </div>

            {/* Столбчатая диаграмма: распределение заявок по цехам */}
            <div style={{ background: '#fff', padding: 20, borderRadius: 8, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
              <h3 style={{ marginTop: 0 }}>Количество заявок по цехам</h3>
              <ResponsiveContainer width="100%" height={260}>
                <BarChart data={charts?.orders_by_workshop || []}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="workshop" />
                  <YAxis />
                  <Tooltip />
                  <Bar dataKey="count" name="Заявок" fill="#2563eb" />
                </BarChart>
              </ResponsiveContainer>
            </div>

            {/* Линейный график: динамика времени простоя по дням */}
            <div style={{ background: '#fff', padding: 20, borderRadius: 8, gridColumn: '1 / -1', boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
              <h3 style={{ marginTop: 0 }}>Динамика времени простоя оборудования (часы)</h3>
              <ResponsiveContainer width="100%" height={260}>
                <LineChart data={dynamics?.dynamics || []}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="date" />
                  <YAxis />
                  <Tooltip />
                  <Legend />
                  <Line type="monotone" dataKey="downtime_hours" name="Простой (ч)" stroke="#dc2626" strokeWidth={2} />
                </LineChart>
              </ResponsiveContainer>
            </div>

                        {/* Таблица 1: Топ-5 оборудования с наибольшим временем простоя */}
            <div style={{ background: '#fff', padding: 20, borderRadius: 8, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
              <h3 style={{ marginTop: 0 }}>Топ-5 оборудования по времени простоя</h3>
              <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 14 }}>
                <thead>
                  <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                    <th style={{ padding: '10px 8px', borderBottom: '1px solid #e2e8f0' }}>Оборудование</th>
                    <th style={{ padding: '10px 8px', borderBottom: '1px solid #e2e8f0', textAlign: 'right' }}>Простой (ч)</th>
                  </tr>
                </thead>
                <tbody>
                  {(dynamics?.top_equipment_downtime || []).length === 0 ? (
                    <tr>
                      <td colSpan={2} style={{ padding: 12, color: '#64748b', textAlign: 'center' }}>Нет данных о простоях за период</td>
                    </tr>
                  ) : (
                    (dynamics?.top_equipment_downtime || []).map((item: any, idx: number) => (
                      <tr key={idx}>
                        <td style={{ padding: '8px', borderBottom: '1px solid #f1f5f9' }}>{item.equipment}</td>
                        <td style={{ padding: '8px', borderBottom: '1px solid #f1f5f9', textAlign: 'right', fontWeight: 600, color: '#dc2626' }}>
                          {item.downtime_hours} ч
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {/* Таблица 2: Рейтинг эффективности ремонтных бригад */}
            <div style={{ background: '#fff', padding: 20, borderRadius: 8, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
              <h3 style={{ marginTop: 0 }}>Рейтинг эффективности ремонтных бригад</h3>
              <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 14 }}>
                <thead>
                  <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                    <th style={{ padding: '10px 8px', borderBottom: '1px solid #e2e8f0' }}>Бригада</th>
                    <th style={{ padding: '10px 8px', borderBottom: '1px solid #e2e8f0', textAlign: 'center' }}>Выполнено</th>
                    <th style={{ padding: '10px 8px', borderBottom: '1px solid #e2e8f0', textAlign: 'right' }}>Ср. время (ч)</th>
                  </tr>
                </thead>
                <tbody>
                  {(dynamics?.brigade_rating || []).length === 0 ? (
                    <tr>
                      <td colSpan={3} style={{ padding: 12, color: '#64748b', textAlign: 'center' }}>Нет завершённых заявок по бригадам</td>
                    </tr>
                  ) : (
                    (dynamics?.brigade_rating || []).map((b: any, idx: number) => (
                      <tr key={idx}>
                        <td style={{ padding: '8px', borderBottom: '1px solid #f1f5f9', fontWeight: 500 }}>{b.brigade_name}</td>
                        <td style={{ padding: '8px', borderBottom: '1px solid #f1f5f9', textAlign: 'center', fontWeight: 600, color: '#16a34a' }}>
                          {b.completed_count}
                        </td>
                        <td style={{ padding: '8px', borderBottom: '1px solid #f1f5f9', textAlign: 'right' }}>{b.avg_hours} ч</td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </main>
    </div>
  );
}

/**
 * Карточка отображения одного ключевого показателя (KPI).
 */
function KpiCard({ title, value, color }: { title: string; value: string | number; color: string }) {
  return (
    <div style={{ background: color, padding: 18, borderRadius: 8, border: '1px solid rgba(0,0,0,0.05)' }}>
      <div style={{ fontSize: 13, color: '#475569', marginBottom: 6 }}>{title}</div>
      <div style={{ fontSize: 28, fontWeight: 700 }}>{value}</div>
    </div>
  );
}

export default App;

