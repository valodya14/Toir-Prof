import { useCallback, useEffect, useMemo, useState } from 'react';
import { api } from '../api/client';

interface EquipmentViewProps {
  syncVersion: number;
  initialFilter?: any;
}

export function EquipmentView({ syncVersion, initialFilter }: EquipmentViewProps) {
  const [workshopId, setWorkshopId] = useState('');
  const [status, setStatus] = useState(initialFilter?.status || '');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [total, setTotal] = useState(0);
  const [sortAsc, setSortAsc] = useState(true);

  const [items, setItems] = useState<any[]>([]);
  const [details, setDetails] = useState<any>(null);

  const loadEquipment = useCallback(async () => {
    try {
      const res = await api.get('/api/equipment', {
        params: {
          workshop_id: workshopId || undefined,
          status: status || undefined,
          search: search || undefined,
          page,
          pageSize,
        },
      });
      setItems(res.data.data?.items || []);
      setTotal(res.data.data?.total || 0);
    } catch {
      // Обработано в client.ts
    }
  }, [workshopId, status, search, page, pageSize]);

  useEffect(() => {
    loadEquipment();
  }, [loadEquipment, syncVersion]);

  useEffect(() => {
    if (initialFilter?.id) openCard(initialFilter.id);
  }, [initialFilter]);

  const sortedItems = useMemo(() => {
    return [...items].sort((a, b) =>
      sortAsc
        ? String(a.inventoryNumber).localeCompare(String(b.inventoryNumber))
        : String(b.inventoryNumber).localeCompare(String(a.inventoryNumber))
    );
  }, [items, sortAsc]);

  const openCard = async (id: number) => {
    try {
      const res = await api.get(`/api/equipment/${id}`);
      setDetails(res.data.data);
    } catch {
      // Обработано в client.ts
    }
  };

  return (
    <div>
      <h2 style={{ margin: '0 0 14px', fontSize: 20 }}>Реестр оборудования предприятия</h2>

      {/* Фильтры */}
      <div style={{ background: '#fff', padding: 14, borderRadius: 10, marginBottom: 16, display: 'flex', flexWrap: 'wrap', gap: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Поиск по инв. № или названию..." style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1', width: 240 }} />
        <select value={workshopId} onChange={(e) => setWorkshopId(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          {[{ v: '', l: 'Все цеха' }, { v: '1', l: 'МСЦ' }, { v: '2', l: 'СТЦ' }, { v: '3', l: 'ЭТЦ' }].map((o) => (
            <option key={o.v} value={o.v}>{o.l}</option>
          ))}
        </select>
        <select value={status} onChange={(e) => setStatus(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          {['', 'в работе', 'в ремонте', 'в простое', 'выведено из эксплуатации'].map((st) => (
            <option key={st} value={st}>{st || 'Все статусы'}</option>
          ))}
        </select>
      </div>

      {/* Таблица оборудования */}
      <div style={{ background: '#fff', borderRadius: 10, padding: 14, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
          <thead>
            <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
              <th onClick={() => setSortAsc(!sortAsc)} style={{ padding: 10, cursor: 'pointer' }}>Инв. № ⇅</th>
              <th style={{ padding: 10 }}>Наименование</th>
              <th style={{ padding: 10 }}>Модель</th>
              <th style={{ padding: 10 }}>Цех</th>
              <th style={{ padding: 10 }}>Статус</th>
            </tr>
          </thead>
          <tbody>
            {sortedItems.map((eq) => (
              <tr key={eq.id} onClick={() => openCard(eq.id)} style={{ borderBottom: '1px solid #f1f5f9', cursor: 'pointer' }}>
                <td style={{ padding: 9, fontWeight: 700, color: '#2563eb' }}>{eq.inventoryNumber}</td>
                <td style={{ padding: 9 }}>{eq.equipmentName}</td>
                <td style={{ padding: 9 }}>{eq.equipmentModel}</td>
                <td style={{ padding: 9 }}>{eq.workshop_name}</td>
                <td style={{ padding: 9 }}><span style={{ background: '#e2e8f0', padding: '2px 8px', borderRadius: 10 }}>{eq.status}</span></td>
              </tr>
            ))}
          </tbody>
        </table>

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 12, fontSize: 13 }}>
          <div>Всего единиц: <strong>{total}</strong></div>
          <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <select value={pageSize} onChange={(e) => { setPageSize(Number(e.target.value)); setPage(1); }} style={{ padding: 4 }}>
              {[25, 50, 100].map((s) => <option key={s} value={s}>{s}</option>)}
            </select>
            <button disabled={page <= 1} onClick={() => setPage(page - 1)} style={{ padding: '4px 10px' }}>←</button>
            <span>Стр. {page}</span>
            <button disabled={page * pageSize >= total} onClick={() => setPage(page + 1)} style={{ padding: '4px 10px' }}>→</button>
          </div>
        </div>
      </div>

      {/* Карточка оборудования с историей статусов и ремонтов */}
      {details && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 80 }}>
          <div style={{ background: '#fff', padding: 24, borderRadius: 10, width: 660, maxWidth: '94vw', maxHeight: '85vh', overflowY: 'auto' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
              <h3 style={{ margin: 0 }}>{details.equipment?.inventoryNumber} — {details.equipment?.equipmentName}</h3>
              <button onClick={() => setDetails(null)} style={{ padding: '4px 10px', cursor: 'pointer' }}>✕</button>
            </div>
            <p style={{ fontSize: 13, margin: '4px 0 14px', color: '#475569' }}>
              Модель: <strong>{details.equipment?.equipmentModel}</strong> | Текущий статус: <strong>{details.equipment?.status}</strong>
            </p>

            <h4 style={{ margin: '10px 0 6px', fontSize: 14 }}>История смены статусов</h4>
            {(details.status_history || []).map((h: any, i: number) => (
              <div key={i} style={{ fontSize: 12, padding: '4px 0', borderBottom: '1px solid #f1f5f9' }}>
                {new Date(h.changedAt).toLocaleString()}: {h.oldStatus || '—'} → <strong>{h.newStatus}</strong>
              </div>
            ))}

            <h4 style={{ margin: '14px 0 6px', fontSize: 14 }}>История заявок на ремонт ({(details.work_orders || []).length})</h4>
            {(details.work_orders || []).map((w: any) => (
              <div key={w.id} style={{ fontSize: 12, padding: '5px 0', borderBottom: '1px solid #f1f5f9' }}>
                <strong>{w.orderNumber}</strong> ({w.orderType}) — статус: <strong>{w.status}</strong>, простой: {w.downtimeHours} ч
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
