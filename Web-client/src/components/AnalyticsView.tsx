import { useCallback, useEffect, useMemo, useState } from 'react';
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
import { exportElementToPdf, exportElementToPng, exportRowsToCsv } from '../utils/exportUtils';
import type { NavSection } from './Layout';

interface FilterPreset {
  name: string;
  workshopId: string;
  period: string;
  orderType: string;
  equipmentId: string;
}

interface AnalyticsViewProps {
  syncVersion: number;
  onNavigate: (section: NavSection, payload?: any) => void;
}

const COLORS = ['#2563eb', '#dc2626', '#eab308', '#16a34a', '#8b5cf6', '#06b6d4'];

export function AnalyticsView({ syncVersion, onNavigate }: AnalyticsViewProps) {
  // Фильтры аналитики (включая квартал, цех, тип заявок и оборудование)
  const [workshopId, setWorkshopId] = useState('');
  const [period, setPeriod] = useState('month');
  const [orderType, setOrderType] = useState('');
  const [equipmentId, setEquipmentId] = useState('');

  // Сохраняемые шаблоны фильтров
  const [presetName, setPresetName] = useState('');
  const [presets, setPresets] = useState<FilterPreset[]>(() => {
    const saved = localStorage.getItem('toir_analytics_presets');
    return saved ? JSON.parse(saved) : [];
  });

  // Данные из API
  const [orders, setOrders] = useState<any[]>([]);
  const [equipments, setEquipments] = useState<any[]>([]);
  const [schedules, setSchedules] = useState<any[]>([]);
  const [materials, setMaterials] = useState<any[]>([]);
  const [dynamicsData, setDynamicsData] = useState<any>(null);
  const [downtimeDetailsOpen, setDowntimeDetailsOpen] = useState(false);

  const loadAnalytics = useCallback(async () => {
    try {
      const daysBack = period === 'day' ? 1 : period === 'week' ? 7 : period === 'quarter' ? 90 : 30;
      const dateFrom = new Date(Date.now() - daysBack * 86400000).toISOString();

      const [woRes, eqRes, scRes, matRes, dynRes] = await Promise.all([
        api.get('/api/work-orders', {
          params: {
            workshop_id: workshopId || undefined,
            type: orderType || undefined,
            date_from: dateFrom,
            pageSize: 200,
          },
        }),
        api.get('/api/equipment', { params: { workshop_id: workshopId || undefined, pageSize: 200 } }),
        api.get('/api/schedule', { params: { workshop_id: workshopId || undefined } }),
        api.get('/api/materials'),
        api.get('/api/analytics/downtime-dynamics', { params: { date_from: dateFrom } }),
      ]);

      setOrders(woRes.data.data?.items || []);
      setEquipments(eqRes.data.data?.items || []);
      setSchedules(scRes.data.data || []);
      setMaterials(matRes.data.data || []);
      setDynamicsData(dynRes.data.data);
    } catch {
      // Логирование выполнено в client.ts
    }
  }, [workshopId, period, orderType]);

  useEffect(() => {
    loadAnalytics();
  }, [loadAnalytics, syncVersion]);

  // Отфильтрованный список заявок по выбранному оборудованию
  const filteredOrders = useMemo(() => {
    if (!equipmentId) return orders;
    const eq = equipments.find((e) => String(e.id) === equipmentId);
    if (!eq) return orders;
    return orders.filter((o) => o.equipment_name?.includes(eq.inventoryNumber));
  }, [orders, equipmentId, equipments]);

  // Агрегаты блока «Сводка по заявкам»
  const ordersByStatus = useMemo(() => {
    const map = new Map<string, number>();
    filteredOrders.forEach((o) => map.set(o.status, (map.get(o.status) || 0) + 1));
    return Array.from(map.entries()).map(([status, count]) => ({ status, count }));
  }, [filteredOrders]);

  const ordersByType = useMemo(() => {
    const map = new Map<string, number>();
    filteredOrders.forEach((o) => map.set(o.orderType, (map.get(o.orderType) || 0) + 1));
    return Array.from(map.entries()).map(([type, count]) => ({ type, count }));
  }, [filteredOrders]);

  const ordersByPriority = useMemo(() => {
    const map = new Map<string, number>();
    filteredOrders.forEach((o) => map.set(o.priority, (map.get(o.priority) || 0) + 1));
    return Array.from(map.entries()).map(([priority, count]) => ({ priority, count }));
  }, [filteredOrders]);

  // Топ-10 оборудования по простоям
  const top10Downtime = useMemo(() => {
    return (dynamicsData?.top_equipment_downtime || []).slice(0, 10);
  }, [dynamicsData]);

  // Топ-10 материалов по стоимости запаса / расхода
  const top10Materials = useMemo(() => {
    return [...materials]
      .map((m) => ({
        name: `${m.article} ${m.materialName}`,
        stock: Number(m.stockQuantity),
        min: Number(m.minQuantity),
        totalValue: Math.round(Number(m.stockQuantity) * Number(m.unitPrice)),
        unit: m.unit,
      }))
      .sort((a, b) => b.totalValue - a.totalValue)
      .slice(0, 10);
  }, [materials]);

  // Сводка «Плановые vs фактические ТО»
  const mroPlanVsFact = useMemo(() => {
    const planned = schedules.length;
    const done = schedules.filter((s) => s.status === 'выполнено').length;
    const overdue = schedules.filter((s) => s.is_overdue).length;
    const inProgress = planned - done - overdue;
    return [
      { category: 'Всего по плану', count: planned },
      { category: 'Выполнено фактически', count: done },
      { category: 'В работе / ожидают', count: Math.max(0, inProgress) },
      { category: 'Просрочено', count: overdue },
    ];
  }, [schedules]);

  const savePreset = () => {
    if (!presetName.trim()) return;
    const updated = [...presets, { name: presetName.trim(), workshopId, period, orderType, equipmentId }];
    setPresets(updated);
    localStorage.setItem('toir_analytics_presets', JSON.stringify(updated));
    setPresetName('');
    emitToast('success', 'Шаблон фильтров сохранён');
  };

  const resetFilters = () => {
    setWorkshopId('');
    setPeriod('month');
    setOrderType('');
    setEquipmentId('');
  };

  const handleServerPdfExport = async () => {
    try {
      const res = await api.post('/api/reports/export', {
        reportType: 'Сводный аналитический отчёт ТОиР',
        workshopId: workshopId ? Number(workshopId) : null,
        dateFrom: new Date(Date.now() - 30 * 86400000).toISOString(),
        dateTo: new Date().toISOString(),
      });
      window.open(res.data.data.download_url, '_blank');
      emitToast('info', 'PDF сформирован (ссылка активна 15 секунд)');
    } catch {
      // Обработано интерцептором
    }
  };
  return (
    <div id="analytics-full-page">
      <h2 style={{ margin: '0 0 14px', fontSize: 20 }}>Расширенная аналитика и отчётность ТОиР</h2>

      {/* Панель фильтров: период (включая квартал), цех, тип заявок, оборудование и шаблоны */}
      <section style={{ background: '#fff', padding: 16, borderRadius: 10, marginBottom: 16, display: 'flex', flexWrap: 'wrap', gap: 10, alignItems: 'center', boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <select value={period} onChange={(e) => setPeriod(e.target.value)} style={{ padding: 8, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="day">За день</option>
          <option value="week">За неделю</option>
          <option value="month">За месяц</option>
          <option value="quarter">За квартал (90 дней)</option>
        </select>

        <select value={workshopId} onChange={(e) => setWorkshopId(e.target.value)} style={{ padding: 8, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все цеха</option>
          <option value="1">Механосборочный цех (МСЦ)</option>
          <option value="2">Сварочно-термический цех (СТЦ)</option>
          <option value="3">Электротехнический цех (ЭТЦ)</option>
        </select>

        <select value={orderType} onChange={(e) => setOrderType(e.target.value)} style={{ padding: 8, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все типы заявок</option>
          <option value="плановая">Плановая</option>
          <option value="аварийная">Аварийная</option>
          <option value="текущая">Текущая</option>
        </select>

        <select value={equipmentId} onChange={(e) => setEquipmentId(e.target.value)} style={{ padding: 8, borderRadius: 6, border: '1px solid #cbd5e1', maxWidth: 220 }}>
          <option value="">Всё оборудование</option>
          {equipments.map((eq) => (
            <option key={eq.id} value={eq.id}>
              {eq.inventoryNumber} — {eq.equipmentName}
            </option>
          ))}
        </select>

        <button onClick={resetFilters} style={{ padding: '8px 12px', borderRadius: 6, border: '1px solid #cbd5e1', cursor: 'pointer', background: '#f8fafc' }}>
          Сбросить
        </button>

        <div style={{ display: 'flex', gap: 6, borderLeft: '1px solid #e2e8f0', paddingLeft: 10 }}>
          <input
            placeholder="Имя шаблона..."
            value={presetName}
            onChange={(e) => setPresetName(e.target.value)}
            style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1', width: 140 }}
          />
          <button onClick={savePreset} style={{ padding: '8px 12px', background: '#0f172a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}>
            Сохранить
          </button>
        </div>

        {presets.map((p, idx) => (
          <button
            key={idx}
            onClick={() => {
              setWorkshopId(p.workshopId);
              setPeriod(p.period);
              setOrderType(p.orderType);
              setEquipmentId(p.equipmentId);
            }}
            style={{ padding: '6px 10px', background: '#e0f2fe', border: '1px solid #7dd3fc', borderRadius: 6, cursor: 'pointer', fontSize: 12 }}
          >
            ★ {p.name}
          </button>
        ))}
      </section>

      {/* Панель экспорта блоков (PNG, CSV, PDF) и всей страницы */}
      <section style={{ display: 'flex', flexWrap: 'wrap', gap: 10, marginBottom: 20 }}>
        <button onClick={() => exportElementToPng('block-downtime', 'downtime_chart.png')} style={{ padding: '8px 14px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          График в PNG
        </button>
        <button onClick={() => exportRowsToCsv(top10Downtime, 'downtime_top10.csv')} style={{ padding: '8px 14px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Таблица в CSV
        </button>
        <button onClick={() => exportElementToPdf('block-downtime', 'Блок анализа простоев')} style={{ padding: '8px 14px', background: '#7c3aed', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Блок в PDF
        </button>
        <button onClick={() => exportElementToPdf('analytics-full-page', 'Полная аналитика ТОиР')} style={{ padding: '8px 14px', background: '#0f172a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Вся страница в PDF
        </button>
        <button onClick={handleServerPdfExport} style={{ padding: '8px 14px', background: '#dc2626', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Отчёт API (ссылка 15с)
        </button>
      </section>

      {/* БЛОК 1: Сводка по заявкам (таблица статусов + круговые диаграммы по типам и приоритетам) */}
      <div style={{ background: '#fff', padding: 18, borderRadius: 10, marginBottom: 20, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <h3 style={{ margin: '0 0 12px', fontSize: 16 }}>1. Сводка по заявкам</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 16 }}>
          <div>
            <div style={{ fontSize: 13, fontWeight: 600, marginBottom: 8 }}>Заявки по статусам</div>
            <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
              <thead>
                <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                  <th style={{ padding: 8 }}>Статус</th>
                  <th style={{ padding: 8, textAlign: 'right' }}>Кол-во</th>
                </tr>
              </thead>
              <tbody>
                {ordersByStatus.map((row) => (
                  <tr
                    key={row.status}
                    onClick={() => onNavigate('orders', { status: row.status })}
                    style={{ borderBottom: '1px solid #f1f5f9', cursor: 'pointer' }}
                  >
                    <td style={{ padding: 8 }}>{row.status}</td>
                    <td style={{ padding: 8, textAlign: 'right', fontWeight: 700 }}>{row.count}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div>
            <div style={{ fontSize: 13, fontWeight: 600, marginBottom: 4 }}>По типам заявок</div>
            <ResponsiveContainer width="100%" height={200}>
              <PieChart>
                <Pie
                  data={ordersByType}
                  dataKey="count"
                  nameKey="type"
                  outerRadius={70}
                  label
                  onClick={(e: any) => onNavigate('orders', { type: e.type ?? e.name })}
                >
                  {ordersByType.map((_, i) => (
                    <Cell key={i} fill={COLORS[i % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>

          <div>
            <div style={{ fontSize: 13, fontWeight: 600, marginBottom: 4 }}>По приоритетам</div>
            <ResponsiveContainer width="100%" height={200}>
              <PieChart>
                <Pie
                  data={ordersByPriority}
                  dataKey="count"
                  nameKey="priority"
                  outerRadius={70}
                  label
                  onClick={(e: any) => onNavigate('orders', { priority: e.priority ?? e.name })}
                >
                  {ordersByPriority.map((_, i) => (
                    <Cell key={i} fill={COLORS[(i + 2) % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </div>
        </div>
      </div>

      {/* БЛОК 2: Анализ простоев (динамика + Топ-10 + кнопка «Детализация») */}
      <div id="block-downtime" style={{ background: '#fff', padding: 18, borderRadius: 10, marginBottom: 20, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
          <h3 style={{ margin: 0, fontSize: 16 }}>2. Анализ простоев оборудования</h3>
          <button
            onClick={() => setDowntimeDetailsOpen(true)}
            style={{ padding: '6px 12px', background: '#eff6ff', color: '#1d4ed8', border: '1px solid #bfdbfe', borderRadius: 6, cursor: 'pointer', fontWeight: 600, fontSize: 13 }}
          >
            Детализация простоев
          </button>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(380px, 1fr))', gap: 16 }}>
          <ResponsiveContainer width="100%" height={230}>
            <LineChart data={dynamicsData?.dynamics || []}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="date" />
              <YAxis />
              <Tooltip />
              <Legend />
              <Line type="monotone" dataKey="downtime_hours" name="Простой (ч)" stroke="#dc2626" strokeWidth={2} />
            </LineChart>
          </ResponsiveContainer>

          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 8 }}>Топ-10 оборудования по простоям</th>
                <th style={{ padding: 8, textAlign: 'right' }}>Простой (ч)</th>
              </tr>
            </thead>
            <tbody>
              {top10Downtime.map((item: any, idx: number) => (
                <tr key={idx} style={{ borderBottom: '1px solid #f1f5f9' }}>
                  <td style={{ padding: 7 }}>{item.equipment}</td>
                                      <td style={{ padding: 7, textAlign: 'right', fontWeight: 700, color: '#dc2626' }}>{item.downtime_hours} ч</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* БЛОК 3: Анализ материалов (Топ-10 по стоимости/расходу и остатки) */}
      <div style={{ background: '#fff', padding: 18, borderRadius: 10, marginBottom: 20, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <h3 style={{ margin: '0 0 12px', fontSize: 16 }}>3. Анализ складских материалов (Топ-10 позиций)</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(380px, 1fr))', gap: 16 }}>
          <ResponsiveContainer width="100%" height={240}>
            <BarChart data={top10Materials}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="name" hide />
              <YAxis />
              <Tooltip />
              <Legend />
              <Bar dataKey="totalValue" name="Стоимость запаса (руб)" fill="#8b5cf6" />
            </BarChart>
          </ResponsiveContainer>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 6, fontSize: 13 }}>
            {top10Materials.map((m, idx) => (
              <div
                key={idx}
                onClick={() => onNavigate('dictionaries')}
                style={{ display: 'flex', justifyContent: 'space-between', padding: '7px 10px', background: '#f8fafc', borderRadius: 6, cursor: 'pointer' }}
              >
                <span>{m.name}</span>
                <strong>{m.stock} {m.unit} ({m.totalValue} ₽)</strong>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* БЛОК 4: Выполнение графика ТО (Плановые vs фактические ТО + мини-календарь) */}
      <div style={{ background: '#fff', padding: 18, borderRadius: 10, marginBottom: 20, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <h3 style={{ margin: '0 0 12px', fontSize: 16 }}>4. Выполнение графика планового ТО</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))', gap: 16 }}>
          <ResponsiveContainer width="100%" height={210}>
            <BarChart data={mroPlanVsFact}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="category" />
              <YAxis />
              <Tooltip />
              <Bar dataKey="count" name="Записей ТО" fill="#16a34a" />
            </BarChart>
          </ResponsiveContainer>

          <div>
            <div style={{ fontSize: 13, fontWeight: 600, marginBottom: 8 }}>Календарная лента ближайших ТО</div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
              {schedules.slice(0, 12).map((s) => {
                const bg = s.is_overdue ? '#fee2e2' : s.is_upcoming ? '#fef3c7' : '#dcfce7';
                const border = s.is_overdue ? '#ef4444' : s.is_upcoming ? '#f59e0b' : '#22c55e';
                return (
                  <div
                    key={s.id}
                    onClick={() => onNavigate('schedule')}
                    style={{ padding: '6px 10px', background: bg, border: `1px solid ${border}`, borderRadius: 6, fontSize: 12, cursor: 'pointer' }}
                  >
                    <strong>{new Date(s.plannedDate).toLocaleDateString()}</strong> — {s.mro_type_name}
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      </div>

      {/* БЛОК 5: Эффективность ремонтных бригад (рейтинг и гистограмма) */}
      <div style={{ background: '#fff', padding: 18, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <h3 style={{ margin: '0 0 12px', fontSize: 16 }}>5. Рейтинг эффективности ремонтных бригад</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(380px, 1fr))', gap: 16 }}>
          <ResponsiveContainer width="100%" height={220}>
            <BarChart data={dynamicsData?.brigade_rating || []}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="brigade_name" />
              <YAxis />
              <Tooltip />
              <Legend />
              <Bar dataKey="completed_count" name="Выполнено заявок" fill="#2563eb" />
              <Bar dataKey="avg_hours" name="Ср. время (ч)" fill="#eab308" />
            </BarChart>
          </ResponsiveContainer>

          <div style={{ display: 'flex', flexDirection: 'column', gap: 8, fontSize: 13 }}>
            {(dynamicsData?.brigade_rating || []).map((b: any, i: number) => (
              <div
                key={i}
                onClick={() => onNavigate('dictionaries')}
                style={{ display: 'flex', justifyContent: 'space-between', padding: '9px 12px', background: '#f8fafc', borderRadius: 6, cursor: 'pointer' }}
              >
                <span><strong>#{i + 1}</strong> {b.brigade_name}</span>
                <span>Выполнено: <strong>{b.completed_count}</strong> | Ср. время: <strong>{b.avg_hours} ч</strong></span>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* Модальное окно детализации простоев */}
      {downtimeDetailsOpen && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 80 }}>
          <div style={{ background: '#fff', padding: 24, borderRadius: 10, width: 640, maxWidth: '92vw', maxHeight: '80vh', overflowY: 'auto' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
              <h3 style={{ margin: 0 }}>Детализация простоев по оборудованию</h3>
              <button onClick={() => setDowntimeDetailsOpen(false)} style={{ padding: '4px 10px', cursor: 'pointer' }}>✕</button>
            </div>
            {top10Downtime.map((d: any, i: number) => (
              <div key={i} style={{ display: 'flex', justifyContent: 'space-between', padding: '8px 0', borderBottom: '1px solid #e2e8f0', fontSize: 14 }}>
                <span>{d.equipment}</span>
                <strong style={{ color: '#dc2626' }}>{d.downtime_hours} ч</strong>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
