import { useCallback, useEffect, useState } from 'react';
import { api, emitToast } from '../api/client';

export function ScheduleView({ syncVersion }: { syncVersion: number }) {
  const [schedules, setSchedules] = useState<any[]>([]);
  const [selectedDate, setSelectedDate] = useState('');

  const loadSchedule = useCallback(async () => {
    try {
      const res = await api.get('/api/schedule');
      setSchedules(res.data.data || []);
    } catch {
      // Обработано в client.ts
    }
  }, []);

  useEffect(() => {
    loadSchedule();
  }, [loadSchedule, syncVersion]);

  const handleCreateOrder = async (id: number) => {
    try {
      await api.post(`/api/schedule/${id}/create-order`);
      emitToast('success', 'Плановая заявка сформирована из графика ТО');
      loadSchedule();
    } catch {
      // Обработано в client.ts
    }
  };

  const visibleItems = selectedDate
    ? schedules.filter((s) => String(s.plannedDate).startsWith(selectedDate))
    : schedules;

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
        <h2 style={{ margin: 0, fontSize: 20 }}>График планово-предупредительного ТО</h2>
        {selectedDate && (
          <button onClick={() => setSelectedDate('')} style={{ padding: '6px 12px', borderRadius: 6, cursor: 'pointer' }}>
            Сбросить дату ({selectedDate})
          </button>
        )}
      </div>

      {/* Интерактивный календарь-лента дат ТО с цветовой индикацией */}
      <div style={{ background: '#fff', padding: 16, borderRadius: 10, marginBottom: 16, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <div style={{ fontSize: 13, fontWeight: 600, marginBottom: 10 }}>Календарь плановых ТО (нажмите на дату для фильтрации):</div>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
          {schedules.map((s) => {
            const isoDay = String(s.plannedDate).slice(0, 10);
            const bg = s.is_overdue ? '#fee2e2' : s.is_upcoming ? '#fef3c7' : '#f1f5f9';
            const border = s.is_overdue ? '#dc2626' : s.is_upcoming ? '#d97706' : '#cbd5e1';
            return (
              <button
                key={s.id}
                onClick={() => setSelectedDate(isoDay)}
                style={{
                  padding: '8px 12px',
                  background: bg,
                  border: `1px solid ${border}`,
                  borderRadius: 8,
                  cursor: 'pointer',
                  textAlign: 'left',
                  fontSize: 12,
                }}
              >
                <div style={{ fontWeight: 700 }}>{new Date(s.plannedDate).toLocaleDateString()}</div>
                <div>{s.mro_type_name}</div>
              </button>
            );
          })}
        </div>
      </div>

      {/* Таблица записей графика ТО */}
      <div style={{ background: '#fff', padding: 14, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
          <thead>
            <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
              <th style={{ padding: 10 }}>Дата</th>
              <th style={{ padding: 10 }}>Оборудование</th>
              <th style={{ padding: 10 }}>Вид ТО</th>
              <th style={{ padding: 10 }}>Статус</th>
              <th style={{ padding: 10 }}>Бригада</th>
              <th style={{ padding: 10 }}>Действие</th>
            </tr>
          </thead>
          <tbody>
            {visibleItems.map((s) => {
              const rowBg = s.is_overdue ? '#fef2f2' : s.is_upcoming ? '#fffbeb' : 'transparent';
              return (
                <tr key={s.id} style={{ background: rowBg, borderBottom: '1px solid #f1f5f9' }}>
                  <td style={{ padding: 9, fontWeight: 600 }}>{new Date(s.plannedDate).toLocaleDateString()}</td>
                  <td style={{ padding: 9 }}>{s.equipment_name}</td>
                  <td style={{ padding: 9 }}>{s.mro_type_name}</td>
                  <td style={{ padding: 9 }}>{s.status}</td>
                  <td style={{ padding: 9 }}>{s.brigade_name || '—'}</td>
                  <td style={{ padding: 9 }}>
                    {s.status !== 'выполнено' && (
                      <button
                        onClick={() => handleCreateOrder(s.id)}
                        style={{ padding: '4px 10px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontSize: 12 }}
                      >
                        Создать заявку
                      </button>
                    )}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
