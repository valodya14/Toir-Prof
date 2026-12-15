import { useCallback, useEffect, useMemo, useState } from 'react';
import { api, emitToast } from '../api/client';

interface OrdersViewProps {
  syncVersion: number;
  initialFilter?: any;
}

export function OrdersView({ syncVersion, initialFilter }: OrdersViewProps) {
  // Фильтры реестра
  const [workshopId, setWorkshopId] = useState('');
  const [status, setStatus] = useState(initialFilter?.status || '');
  const [priority, setPriority] = useState(initialFilter?.priority || '');
  const [orderType, setOrderType] = useState(initialFilter?.type || '');
  const [dateFrom, setDateFrom] = useState('');
  const [dateTo, setDateTo] = useState('');
  const [search, setSearch] = useState('');

  // Пагинация и сортировка
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [total, setTotal] = useState(0);
  const [sortField, setSortField] = useState<'orderNumber' | 'status' | 'priority' | 'plannedEnd'>('orderNumber');
  const [sortAsc, setSortAsc] = useState(false);

  // Данные и модальные окна
  const [orders, setOrders] = useState<any[]>([]);
  const [equipments, setEquipments] = useState<any[]>([]);
  const [brigades, setBrigades] = useState<any[]>([]);
  const [selectedDetails, setSelectedDetails] = useState<any>(null);
  const [assignBrigadeId, setAssignBrigadeId] = useState('');

  // Модалка создания заявки + подсветка ошибок валидации (400)
  const [createOpen, setCreateOpen] = useState(false);
  const [formEqId, setFormEqId] = useState('');
  const [formType, setFormType] = useState('текущая');
  const [formPriority, setFormPriority] = useState('средний');
  const [formDesc, setFormDesc] = useState('');
  const [formReason, setFormReason] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});

  const loadOrders = useCallback(async () => {
    try {
      const [woRes, eqRes, brRes] = await Promise.all([
        api.get('/api/work-orders', {
          params: {
            workshop_id: workshopId || undefined,
            status: status || undefined,
            priority: priority || undefined,
            type: orderType || undefined,
            date_from: dateFrom || undefined,
            date_to: dateTo || undefined,
            search: search || undefined,
            page,
            pageSize,
          },
        }),
        api.get('/api/equipment', { params: { pageSize: 100 } }),
        api.get('/api/brigades'),
      ]);
      setOrders(woRes.data.data?.items || []);
      setTotal(woRes.data.data?.total || 0);
      setEquipments(eqRes.data.data?.items || []);
      setBrigades(brRes.data.data || []);
    } catch {
      // Логируется в client.ts
    }
  }, [workshopId, status, priority, orderType, dateFrom, dateTo, search, page, pageSize]);

  useEffect(() => {
    loadOrders();
  }, [loadOrders, syncVersion]);

  useEffect(() => {
    if (initialFilter?.id) {
      openDetails(initialFilter.id);
    }
  }, [initialFilter]);

  // Сортировка текущей страницы
  const sortedOrders = useMemo(() => {
    return [...orders].sort((a, b) => {
      const valA = String(a[sortField] ?? '');
      const valB = String(b[sortField] ?? '');
      return sortAsc ? valA.localeCompare(valB) : valB.localeCompare(valA);
    });
  }, [orders, sortField, sortAsc]);

  const toggleSort = (field: typeof sortField) => {
    if (sortField === field) setSortAsc(!sortAsc);
    else {
      setSortField(field);
      setSortAsc(true);
    }
  };

  const openDetails = async (id: number) => {
    try {
      const res = await api.get(`/api/work-orders/${id}`);
      setSelectedDetails(res.data.data);
    } catch {
      // Ошибка обработана интерцептором
    }
  };

  const handleCreateOrder = async (e: React.FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!formEqId) errs.equipmentId = 'Выберите оборудование';
    if (!formDesc.trim()) errs.description = 'Укажите описание неисправности';
    if (formType === 'аварийная' && !formReason.trim()) errs.failureReason = 'Причина отказа обязательна для аварийной заявки';

    if (Object.keys(errs).length > 0) {
      setFieldErrors(errs);
      emitToast('warning', 'Проверьте подсвеченные поля формы (400)');
      return;
    }

    setFieldErrors({});
    try {
      await api.post('/api/work-orders', {
        equipmentId: Number(formEqId),
        orderType: formType,
        priority: formPriority,
        description: formDesc,
        failureReason: formReason || null,
        plannedStart: new Date(Date.now() + 600000).toISOString(),
        plannedEnd: new Date(Date.now() + 14400000).toISOString(),
        brigadeId: brigades[0]?.id || null,
      });
      emitToast('success', 'Заявка успешно создана');
      setCreateOpen(false);
      setFormDesc('');
      setFormReason('');
      loadOrders();
    } catch (err: any) {
      const msg = err.response?.data?.message || '';
      if (msg.includes('failure_reason')) setFieldErrors({ failureReason: msg });
    }
  };

  const handleAssign = async (orderId: number) => {
    if (!assignBrigadeId) return;
    try {
      await api.post(`/api/work-orders/${orderId}/assign`, { brigadeId: Number(assignBrigadeId) });
      emitToast('success', 'Бригада назначена');
      openDetails(orderId);
      loadOrders();
    } catch {
      // Обработано интерцептором
    }
  };

  const handleCloseOrder = async (orderId: number) => {
    try {
      await api.post(`/api/work-orders/${orderId}/close`);
      emitToast('success', 'Заявка закрыта, простой пересчитан');
      openDetails(orderId);
      loadOrders();
    } catch {
      // Обработано интерцептором
    }
  };
  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
        <h2 style={{ margin: 0, fontSize: 20 }}>Реестр заявок на ремонт и обслуживание</h2>
        <button
          onClick={() => {
            setFormEqId(equipments[0]?.id ? String(equipments[0].id) : '');
            setFieldErrors({});
            setCreateOpen(true);
          }}
          style={{ padding: '8px 16px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}
        >
          + Новая заявка
        </button>
      </div>

      {/* Панель расширенной фильтрации */}
      <div style={{ background: '#fff', padding: 14, borderRadius: 10, marginBottom: 16, display: 'flex', flexWrap: 'wrap', gap: 8, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Поиск по № заявки / инв. №..." style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1', width: 200 }} />
        <select value={workshopId} onChange={(e) => setWorkshopId(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все цеха</option>
          <option value="1">МСЦ</option>
          <option value="2">СТЦ</option>
          <option value="3">ЭТЦ</option>
        </select>
        <select value={status} onChange={(e) => setStatus(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все статусы</option>
          <option value="создана">создана</option>
          <option value="назначена">назначена</option>
          <option value="в работе">в работе</option>
          <option value="выполнена">выполнена</option>
          <option value="закрыта">закрыта</option>
        </select>
        <select value={priority} onChange={(e) => setPriority(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все приоритеты</option>
          <option value="низкий">низкий</option>
          <option value="средний">средний</option>
          <option value="высокий">высокий</option>
          <option value="критический">критический</option>
        </select>
        <select value={orderType} onChange={(e) => setOrderType(e.target.value)} style={{ padding: 7, borderRadius: 6, border: '1px solid #cbd5e1' }}>
          <option value="">Все типы</option>
          <option value="плановая">плановая</option>
          <option value="аварийная">аварийная</option>
          <option value="текущая">текущая</option>
        </select>
        <input type="date" value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} style={{ padding: 6, borderRadius: 6, border: '1px solid #cbd5e1' }} />
        <input type="date" value={dateTo} onChange={(e) => setDateTo(e.target.value)} style={{ padding: 6, borderRadius: 6, border: '1px solid #cbd5e1' }} />
      </div>

      {/* Таблица заявок с сортировкой и пагинацией */}
      <div style={{ background: '#fff', borderRadius: 10, padding: 14, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
          <thead>
            <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
              <th onClick={() => toggleSort('orderNumber')} style={{ padding: 10, cursor: 'pointer' }}>Номер ⇅</th>
              <th style={{ padding: 10 }}>Оборудование</th>
              <th style={{ padding: 10 }}>Цех</th>
              <th style={{ padding: 10 }}>Тип</th>
              <th onClick={() => toggleSort('priority')} style={{ padding: 10, cursor: 'pointer' }}>Приоритет ⇅</th>
              <th onClick={() => toggleSort('status')} style={{ padding: 10, cursor: 'pointer' }}>Статус ⇅</th>
              <th style={{ padding: 10 }}>Бригада</th>
              <th onClick={() => toggleSort('plannedEnd')} style={{ padding: 10, cursor: 'pointer' }}>План. окончание ⇅</th>
            </tr>
          </thead>
          <tbody>
            {sortedOrders.map((o) => (
              <tr key={o.id} onClick={() => openDetails(o.id)} style={{ borderBottom: '1px solid #f1f5f9', cursor: 'pointer' }}>
                <td style={{ padding: 9, fontWeight: 700, color: '#2563eb' }}>{o.orderNumber}</td>
                <td style={{ padding: 9 }}>{o.equipment_name}</td>
                <td style={{ padding: 9 }}>{o.workshop_name}</td>
                <td style={{ padding: 9 }}>{o.orderType}</td>
                <td style={{ padding: 9, fontWeight: 600 }}>{o.priority}</td>
                <td style={{ padding: 9 }}><span style={{ background: '#e2e8f0', padding: '2px 8px', borderRadius: 10 }}>{o.status}</span></td>
                <td style={{ padding: 9 }}>{o.brigade_name || '—'}</td>
                <td style={{ padding: 9 }}>{new Date(o.plannedEnd).toLocaleString()}</td>
              </tr>
            ))}
          </tbody>
        </table>

        {/* Пагинация 25/50/100 */}
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 12, fontSize: 13 }}>
          <div>Всего записей: <strong>{total}</strong></div>
          <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <span>Строк:</span>
            <select value={pageSize} onChange={(e) => { setPageSize(Number(e.target.value)); setPage(1); }} style={{ padding: 4 }}>
              <option value={25}>25</option>
              <option value={50}>50</option>
              <option value={100}>100</option>
            </select>
            <button disabled={page <= 1} onClick={() => setPage(page - 1)} style={{ padding: '4px 10px' }}>←</button>
            <span>Стр. {page}</span>
            <button disabled={page * pageSize >= total} onClick={() => setPage(page + 1)} style={{ padding: '4px 10px' }}>→</button>
          </div>
        </div>
      </div>

      {/* Детальная карточка заявки с таймлайном статусов */}
      {selectedDetails && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 80 }}>
          <div style={{ background: '#fff', padding: 24, borderRadius: 10, width: 640, maxWidth: '94vw', maxHeight: '85vh', overflowY: 'auto' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
              <h3 style={{ margin: 0 }}>Карточка заявки {selectedDetails.work_order?.orderNumber}</h3>
              <button onClick={() => setSelectedDetails(null)} style={{ padding: '4px 10px', cursor: 'pointer' }}>✕</button>
            </div>
            <p style={{ fontSize: 14, margin: '6px 0' }}><strong>Статус:</strong> {selectedDetails.work_order?.status} | <strong>Приоритет:</strong> {selectedDetails.work_order?.priority}</p>
            <p style={{ fontSize: 14, margin: '6px 0' }}><strong>Описание:</strong> {selectedDetails.work_order?.description}</p>

            <div style={{ display: 'flex', gap: 8, margin: '14px 0', flexWrap: 'wrap' }}>
              <select value={assignBrigadeId} onChange={(e) => setAssignBrigadeId(e.target.value)} style={{ padding: 6 }}>
                <option value="">Выберите бригаду...</option>
                {brigades.map((b) => <option key={b.id} value={b.id}>{b.brigadeName}</option>)}
              </select>
              <button onClick={() => handleAssign(selectedDetails.work_order.id)} style={{ padding: '6px 12px', background: '#0284c7', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}>
                Назначить бригаду
              </button>
              <button onClick={() => handleCloseOrder(selectedDetails.work_order.id)} style={{ padding: '6px 12px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer' }}>
                Закрыть заявку
              </button>
            </div>

            <h4 style={{ margin: '12px 0 6px', fontSize: 14 }}>Таймлайн статусов</h4>
            {(selectedDetails.timeline || []).length === 0 ? (
              <div style={{ fontSize: 12, color: '#64748b' }}>Создана: {new Date(selectedDetails.work_order?.createdAt).toLocaleString()}</div>
            ) : (
              selectedDetails.timeline.map((t: any, i: number) => (
                <div key={i} style={{ fontSize: 12, padding: '4px 0', borderBottom: '1px solid #f1f5f9' }}>
                  {new Date(t.createdAt).toLocaleString()} — {t.oldValue} → <strong>{t.newValue}</strong>
                </div>
              ))
            )}
          </div>
        </div>
      )}

      {/* Модальное окно создания заявки с подсветкой ошибочных полей (400) */}
      {createOpen && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.5)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 80 }}>
          <form onSubmit={handleCreateOrder} style={{ background: '#fff', padding: 24, borderRadius: 10, width: 460, maxWidth: '94vw' }}>
            <h3 style={{ marginTop: 0 }}>Создание новой заявки</h3>
            <div style={{ marginBottom: 10 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600 }}>Оборудование</label>
              <select value={formEqId} onChange={(e) => setFormEqId(e.target.value)} style={{ width: '100%', padding: 7, border: fieldErrors.equipmentId ? '2px solid #dc2626' : '1px solid #cbd5e1' }}>
                {equipments.map((eq) => <option key={eq.id} value={eq.id}>{eq.inventoryNumber} — {eq.equipmentName}</option>)}
              </select>
              {fieldErrors.equipmentId && <div style={{ color: '#dc2626', fontSize: 12 }}>{fieldErrors.equipmentId}</div>}
            </div>
                        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, marginBottom: 10 }}>
              <div>
                <label style={{ display: 'block', fontSize: 13, fontWeight: 600 }}>Тип заявки</label>
                <select value={formType} onChange={(e) => setFormType(e.target.value)} style={{ width: '100%', padding: 7 }}>
                  {['текущая', 'аварийная', 'плановая'].map((t) => (
                    <option key={t} value={t}>{t}</option>
                  ))}
                </select>
              </div>
              <div>
                <label style={{ display: 'block', fontSize: 13, fontWeight: 600 }}>Приоритет</label>
                <select value={formPriority} onChange={(e) => setFormPriority(e.target.value)} style={{ width: '100%', padding: 7 }}>
                  {['низкий', 'средний', 'высокий', 'критический'].map((p) => (
                    <option key={p} value={p}>{p}</option>
                  ))}
                </select>
              </div>
            </div>
            <div style={{ marginBottom: 10 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600 }}>Описание работ *</label>
              <textarea
                value={formDesc}
                onChange={(e) => setFormDesc(e.target.value)}
                rows={3}
                style={{ width: '100%', padding: 7, boxSizing: 'border-box', border: fieldErrors.description ? '2px solid #dc2626' : '1px solid #cbd5e1' }}
              />
              {fieldErrors.description && <div style={{ color: '#dc2626', fontSize: 12 }}>{fieldErrors.description}</div>}
            </div>
            <div style={{ marginBottom: 14 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600 }}>Причина отказа (обязательно для аварийной)</label>
              <input
                value={formReason}
                onChange={(e) => setFormReason(e.target.value)}
                style={{ width: '100%', padding: 7, boxSizing: 'border-box', border: fieldErrors.failureReason ? '2px solid #dc2626' : '1px solid #cbd5e1' }}
              />
              {fieldErrors.failureReason && <div style={{ color: '#dc2626', fontSize: 12 }}>{fieldErrors.failureReason}</div>}
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
              <button type="button" onClick={() => setCreateOpen(false)} style={{ padding: '7px 14px' }}>Отмена</button>
              <button type="submit" style={{ padding: '7px 14px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, fontWeight: 600 }}>Создать</button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
}

