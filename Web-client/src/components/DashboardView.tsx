import { useCallback, useEffect, useState } from 'react';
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
import { api, emitToast } from '../api/client';
import type { NavSection } from './Layout';

interface DashboardViewProps {
  syncVersion: number;
  onNavigate: (section: NavSection, filterPayload?: any) => void;
}

const COLORS = ['#2563eb', '#dc2626', '#eab308', '#16a34a', '#8b5cf6'];

export function DashboardView({ syncVersion, onNavigate }: DashboardViewProps) {
  const [loading, setLoading] = useState(true);
  const [lastUpdated, setLastUpdated] = useState<string>('');
  const [summary, setSummary] = useState<any>(null);
  const [charts, setCharts] = useState<any>(null);
  const [dynamics, setDynamics] = useState<any>(null);
  const [recentOrders, setRecentOrders] = useState<any[]>([]);
  const [violations, setViolations] = useState<{ title: string; detail: string; section: NavSection; item?: any }[]>([]);

  const loadDashboard = useCallback(async (manual = false) => {
    setLoading(true);
    try {
      const [sumRes, chartsRes, dynRes, woRes, ovRes] = await Promise.all([
        api.get('/api/analytics/dashboard-summary'),
        api.get('/api/analytics/charts', { params: { period: 'month' } }),
        api.get('/api/analytics/downtime-dynamics'),
        api.get('/api/work-orders', { params: { page: 1, pageSize: 10 } }),
        api.get('/api/schedule/overdue'),
      ]);

      setSummary(sumRes.data.data);
      setCharts(chartsRes.data.data);
      setDynamics(dynRes.data.data);

      const orders = woRes.data.data?.items || [];
      setRecentOrders(orders);

      // Формирование блока «Нарушения и просрочки»
      const violList: typeof violations = [];
      orders
        .filter((o: any) => new Date(o.plannedEnd) < new Date() && !['выполнена', 'закрыта', 'отменена'].includes(o.status))
        .forEach((o: any) => {
          violList.push({
            title: `Просрочена заявка ${o.orderNumber}`,
            detail: `${o.equipment_name} — плановый срок истёк`,
            section: 'orders',
            item: o,
          });
        });

      (ovRes.data.data || []).forEach((s: any) => {
        violList.push({
          title: `Нарушение графика ТО #${s.id}`,
          detail: `Плановая дата: ${new Date(s.plannedDate).toLocaleDateString()}`,
          section: 'schedule',
        });
      });

      setViolations(violList);
      setLastUpdated(new Date().toLocaleTimeString());
      if (manual) emitToast('success', 'Данные дашборда обновлены');
    } catch {
      // Ошибки логируются в client.ts
    } finally {
      setLoading(false);
    }
  }, []);

  // Первичная загрузка, реакция на SSE и автообновление каждые 60 секунд
  useEffect(() => {
    loadDashboard(false);
    const interval = window.setInterval(() => loadDashboard(false), 60000);
    return () => clearInterval(interval);
  }, [loadDashboard, syncVersion]);

  const kpiCards = summary
    ? [
        { title: 'Всего оборудования', value: summary.total_equipment, trend: '▲ Парк в реестре', color: '#eff6ff', trendColor: '#1d4ed8' },
        { title: 'В ремонте сейчас', value: summary.in_repair_equipment, trend: summary.in_repair_equipment > 0 ? '▲ Требует контроля' : '● Простоя нет', color: '#fef2f2', trendColor: '#dc2626' },
        { title: 'Активные заявки', value: summary.active_orders, trend: `Сегодня новых: +${summary.today_orders ?? 0}`, color: '#fefce8', trendColor: '#b45309' },
        { title: 'Выполнено заявок', value: summary.completed_orders ?? 0, trend: '▲ Закрыто в срок', color: '#f0fdf4', trendColor: '#15803d' },
        { title: 'Ср. время ремонта', value: `${summary.avg_completion_hours ?? 0} ч`, trend: `Простой: ${summary.total_downtime_hours} ч`, color: '#f5f3ff', trendColor: '#6d28d9' },
        { title: 'Выполнение ТО (%)', value: `${summary.mro_completion_percent}%`, trend: summary.mro_completion_percent >= 80 ? '▲ Норматив выполнен' : '▼ Ниже норматива', color: '#ecfeff', trendColor: '#0e7490' },
      ]
    : [];
  return (
    <div>
      {/* Заголовок и кнопка принудительного обновления */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16, flexWrap: 'wrap', gap: 10 }}>
        <div>
          <h2 style={{ margin: 0, fontSize: 20 }}>Оперативный дашборд предприятия</h2>
          <span style={{ fontSize: 12, color: '#64748b' }}>Автообновление каждые 60 сек • Обновлено: {lastUpdated || '...'}</span>
        </div>
        <button
          onClick={() => loadDashboard(true)}
          disabled={loading}
          style={{
            padding: '8px 16px',
            background: '#2563eb',
            color: '#fff',
            border: 'none',
            borderRadius: 6,
            cursor: 'pointer',
            fontWeight: 600,
          }}
        >
          {loading ? 'Загрузка...' : '↻ Обновить'}
        </button>
      </div>

      {/* 6 карточек KPI с индикацией тренда (адаптивная сетка) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: 14, marginBottom: 20 }}>
        {kpiCards.map((c, idx) => (
          <div key={idx} style={{ background: c.color, padding: 16, borderRadius: 10, border: '1px solid rgba(0,0,0,0.06)' }}>
            <div style={{ fontSize: 13, color: '#475569', marginBottom: 6 }}>{c.title}</div>
            <div style={{ fontSize: 26, fontWeight: 700, marginBottom: 4 }}>{c.value}</div>
            <div style={{ fontSize: 12, fontWeight: 600, color: c.trendColor }}>{c.trend}</div>
          </div>
        ))}
      </div>

      {/* Ряд 1: Интерактивные диаграммы с детализацией по клику */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(420px, 1fr))', gap: 20, marginBottom: 20 }}>
        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 4px', fontSize: 16 }}>Распределение оборудования по статусам</h3>
          <div style={{ fontSize: 12, color: '#64748b', marginBottom: 8 }}>Нажмите на сектор для перехода к списку оборудования</div>
          <ResponsiveContainer width="100%" height={240}>
            <PieChart>
              <Pie
                data={charts?.equipment_by_status || []}
                dataKey="count"
                nameKey="status"
                cx="50%"
                cy="50%"
                outerRadius={85}
                label
                style={{ cursor: 'pointer' }}
                onClick={(entry: any) => onNavigate('equipment', { status: entry.status ?? entry.name })}
              >
                {(charts?.equipment_by_status || []).map((_: any, index: number) => (
                  <Cell key={index} fill={COLORS[index % COLORS.length]} />
                ))}
              </Pie>
              <Tooltip />
              <Legend />
            </PieChart>
          </ResponsiveContainer>
        </div>

        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 4px', fontSize: 16 }}>Заявки по цехам</h3>
          <div style={{ fontSize: 12, color: '#64748b', marginBottom: 8 }}>Нажмите на столбец для перехода к заявкам цеха</div>
          <ResponsiveContainer width="100%" height={240}>
            <BarChart
              data={charts?.orders_by_workshop || []}
              onClick={(state) => {
                if (state?.activeLabel) onNavigate('orders', { workshopName: state.activeLabel });
              }}
            >
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="workshop" />
              <YAxis />
              <Tooltip />
              <Bar dataKey="count" name="Заявок" fill="#2563eb" style={{ cursor: 'pointer' }} />
            </BarChart>
          </ResponsiveContainer>
        </div>
      </div>

      {/* Ряд 2: Линейный график динамики за 30 дней и Топ-5 оборудования по простоям */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(420px, 1fr))', gap: 20, marginBottom: 20 }}>
        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 10px', fontSize: 16 }}>Динамика заявок и простоев за 30 дней</h3>
          <ResponsiveContainer width="100%" height={230}>
            <LineChart data={dynamics?.dynamics || []}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="date" />
              <YAxis />
              <Tooltip />
              <Legend />
              <Line type="monotone" dataKey="orders_count" name="Заявок (шт)" stroke="#2563eb" strokeWidth={2} />
              <Line type="monotone" dataKey="downtime_hours" name="Простой (ч)" stroke="#dc2626" strokeWidth={2} />
            </LineChart>
          </ResponsiveContainer>
        </div>

        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 10px', fontSize: 16 }}>Топ-5 оборудования по простоям</h3>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 8 }}>Оборудование</th>
                <th style={{ padding: 8, textAlign: 'right' }}>Простой (ч)</th>
              </tr>
            </thead>
            <tbody>
              {(dynamics?.top_equipment_downtime || []).map((item: any, idx: number) => (
                <tr
                  key={idx}
                  onClick={() => onNavigate('equipment')}
                  style={{ borderBottom: '1px solid #f1f5f9', cursor: 'pointer' }}
                >
                  <td style={{ padding: 8 }}>{item.equipment}</td>
                  <td style={{ padding: 8, textAlign: 'right', fontWeight: 700, color: '#dc2626' }}>{item.downtime_hours} ч</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* Ряд 3: Таблица 10 последних заявок и блок «Нарушения и просрочки» */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(420px, 1fr))', gap: 20 }}>
        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 10px', fontSize: 16 }}>10 последних заявок</h3>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 8 }}>Номер</th>
                <th style={{ padding: 8 }}>Оборудование</th>
                <th style={{ padding: 8 }}>Приоритет</th>
                <th style={{ padding: 8 }}>Статус</th>
              </tr>
            </thead>
            <tbody>
              {recentOrders.map((o) => {
                const prioColor = o.priority === 'критический' ? '#dc2626' : o.priority === 'высокий' ? '#d97706' : '#2563eb';
                return (
                  <tr
                    key={o.id}
                    onClick={() => onNavigate('orders', o)}
                    style={{ borderBottom: '1px solid #f1f5f9', cursor: 'pointer' }}
                  >
                    <td style={{ padding: 8, fontWeight: 600 }}>{o.orderNumber}</td>
                    <td style={{ padding: 8 }}>{o.equipment_name}</td>
                    <td style={{ padding: 8 }}>
                      <span style={{ color: prioColor, fontWeight: 700 }}>{o.priority}</span>
                    </td>
                    <td style={{ padding: 8 }}>
                      <span style={{ background: '#e2e8f0', padding: '2px 8px', borderRadius: 10, fontSize: 12 }}>{o.status}</span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <h3 style={{ margin: '0 0 10px', fontSize: 16, color: '#dc2626' }}>Нарушения и просрочки ({violations.length})</h3>
          {violations.length === 0 ? (
            <div style={{ color: '#16a34a', fontSize: 14, padding: '12px 0' }}>Активных просрочек по заявкам и графику ТО нет.</div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              {violations.map((v, i) => (
                <div
                  key={i}
                  onClick={() => onNavigate(v.section, v.item)}
                  style={{
                    padding: '10px 12px',
                    background: '#fef2f2',
                    borderLeft: '4px solid #dc2626',
                    borderRadius: 6,
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ fontWeight: 700, fontSize: 13, color: '#991b1b' }}>{v.title}</div>
                  <div style={{ fontSize: 12, color: '#7f1d1d' }}>{v.detail}</div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
