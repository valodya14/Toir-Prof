import { useCallback, useEffect, useState } from 'react';
import { api, emitToast } from '../api/client';

const WORKSHOPS_LIST = [
  { id: 1, code: 'МСЦ', name: 'Механосборочный цех (МСЦ)', head: 'Иванов Сергей Петрович', profile: 'Токарная, фрезерная и расточная металлообработка' },
  { id: 2, code: 'СТЦ', name: 'Сварочно-термический цех (СТЦ)', head: 'Петров Дмитрий Николаевич', profile: 'Сварка металлоконструкций и термообработка деталей' },
  { id: 3, code: 'ЭТЦ', name: 'Электротехнический цех (ЭТЦ)', head: 'Сидоров Михаил Иванович', profile: 'Обслуживание силового электрооборудования и систем ЧПУ' },
];

export function DictionariesView({ syncVersion }: { syncVersion: number }) {
  const [tab, setTab] = useState<'mro' | 'materials' | 'brigades' | 'workshops'>('mro');
  const [mroTypes, setMroTypes] = useState<any[]>([]);
  const [materials, setMaterials] = useState<any[]>([]);
  const [brigades, setBrigades] = useState<any[]>([]);
  const [equipments, setEquipments] = useState<any[]>([]);

  const [code, setCode] = useState('');
  const [typeName, setTypeName] = useState('');
  const [periodDays, setPeriodDays] = useState('30');
  const [durationHours, setDurationHours] = useState('4');

  const loadAll = useCallback(async () => {
    try {
      const [mroRes, matRes, brRes, eqRes] = await Promise.all([
        api.get('/api/mro-types', { params: { onlyActive: false } }),
        api.get('/api/materials'),
        api.get('/api/brigades'),
        api.get('/api/equipment', { params: { pageSize: 200 } }),
      ]);
      setMroTypes(mroRes.data.data || []);
      setMaterials(matRes.data.data || []);
      setBrigades(brRes.data.data || []);
      setEquipments(eqRes.data.data?.items || []);
    } catch {
      // Обработано в client.ts
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll, syncVersion]);

  const handleAddMro = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!code.trim() || !typeName.trim()) {
      emitToast('warning', 'Заполните код и наименование вида ТО');
      return;
    }
    try {
      await api.post('/api/mro-types', {
        code,
        typeName,
        periodDays: Number(periodDays) || null,
        plannedDurationHours: Number(durationHours) || 1,
        description: null,
      });
      emitToast('success', 'Вид ТО добавлен');
      setCode('');
      setTypeName('');
      loadAll();
    } catch {
      // Обработано в client.ts
    }
  };

  const handleDeactivateMro = async (id: number) => {
    try {
      await api.patch(`/api/mro-types/${id}/deactivate`);
      emitToast('success', 'Вид ТО деактивирован');
      loadAll();
    } catch {
      // Обработано в client.ts
    }
  };

  return (
    <div>
      <h2 style={{ margin: '0 0 14px', fontSize: 20 }}>Справочники (НСИ)</h2>

      <div style={{ display: 'flex', gap: 8, marginBottom: 16, flexWrap: 'wrap' }}>
        {[
          { id: 'mro', label: 'Виды ТО и нормативы' },
          { id: 'materials', label: 'Складские материалы' },
          { id: 'brigades', label: 'Ремонтные бригады' },
          { id: 'workshops', label: 'Цеха предприятия' },
        ].map((t) => (
          <button
            key={t.id}
            onClick={() => setTab(t.id as any)}
            style={{
              padding: '8px 14px',
              borderRadius: 6,
              border: 'none',
              cursor: 'pointer',
              fontWeight: 600,
              background: tab === t.id ? '#2563eb' : '#e2e8f0',
              color: tab === t.id ? '#fff' : '#0f172a',
            }}
          >
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'mro' && (
        <div style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <form onSubmit={handleAddMro} style={{ display: 'flex', flexWrap: 'wrap', gap: 8, marginBottom: 14 }}>
            <input value={code} onChange={(e) => setCode(e.target.value)} placeholder="Код (ТО-3)" style={{ padding: 7, width: 110 }} />
            <input value={typeName} onChange={(e) => setTypeName(e.target.value)} placeholder="Наименование вида ТО" style={{ padding: 7, width: 240 }} />
            <input type="number" value={periodDays} onChange={(e) => setPeriodDays(e.target.value)} placeholder="Период (дн)" style={{ padding: 7, width: 110 }} />
            <input type="number" value={durationHours} onChange={(e) => setDurationHours(e.target.value)} placeholder="Часы" style={{ padding: 7, width: 90 }} />
            <button type="submit" style={{ padding: '7px 14px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
              + Добавить вид ТО
            </button>
          </form>

          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 9 }}>Код</th>
                <th style={{ padding: 9 }}>Наименование</th>
                <th style={{ padding: 9 }}>Периодичность (дн)</th>
                <th style={{ padding: 9 }}>Норма времени (ч)</th>
                <th style={{ padding: 9 }}>Статус</th>
                <th style={{ padding: 9 }}>Действие</th>
              </tr>
            </thead>
            <tbody>
              {mroTypes.map((m) => (
                <tr key={m.id} style={{ borderBottom: '1px solid #f1f5f9' }}>
                  <td style={{ padding: 8, fontWeight: 700 }}>{m.code}</td>
                  <td style={{ padding: 8 }}>{m.typeName}</td>
                  <td style={{ padding: 8 }}>{m.periodDays ?? 'По состоянию'}</td>
                  <td style={{ padding: 8 }}>{m.plannedDurationHours}</td>
                  <td style={{ padding: 8 }}>{m.isActive === 1 ? 'Активен' : 'Архив'}</td>
                  <td style={{ padding: 8 }}>
                    {m.isActive === 1 && (
                      <button onClick={() => handleDeactivateMro(m.id)} style={{ padding: '4px 8px', background: '#fee2e2', color: '#dc2626', border: 'none', borderRadius: 4, cursor: 'pointer', fontSize: 12 }}>
                        Деактивировать
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'materials' && (
        <div style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 9 }}>Артикул</th>
                <th style={{ padding: 9 }}>Наименование</th>
                <th style={{ padding: 9 }}>Остаток</th>
                <th style={{ padding: 9 }}>Мин. порог</th>
                <th style={{ padding: 9 }}>Цена (руб)</th>
                <th style={{ padding: 9 }}>Склад</th>
              </tr>
            </thead>
            <tbody>
              {materials.map((m) => (
                <tr key={m.id} style={{ borderBottom: '1px solid #f1f5f9', background: m.is_low_stock ? '#fef2f2' : 'transparent' }}>
                  <td style={{ padding: 8, fontWeight: 700 }}>{m.article}</td>
                  <td style={{ padding: 8 }}>{m.materialName}</td>
                  <td style={{ padding: 8, fontWeight: 700, color: m.is_low_stock ? '#dc2626' : '#16a34a' }}>{m.stockQuantity} {m.unit}</td>
                  <td style={{ padding: 8 }}>{m.minQuantity}</td>
                  <td style={{ padding: 8 }}>{m.unitPrice} ₽</td>
                  <td style={{ padding: 8 }}>{m.storageLocation}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'brigades' && (
        <div style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 9 }}>Код</th>
                <th style={{ padding: 9 }}>Наименование бригады</th>
                <th style={{ padding: 9 }}>Специализация</th>
              </tr>
            </thead>
            <tbody>
              {brigades.map((b) => (
                <tr key={b.id} style={{ borderBottom: '1px solid #f1f5f9' }}>
                  <td style={{ padding: 8, fontWeight: 700 }}>{b.code}</td>
                  <td style={{ padding: 8 }}>{b.brigadeName}</td>
                  <td style={{ padding: 8 }}>{b.specialization}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

            {tab === 'workshops' && (
        <div style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                <th style={{ padding: 9 }}>Код</th>
                <th style={{ padding: 9 }}>Наименование цеха</th>
                <th style={{ padding: 9 }}>Ответственный мастер</th>
                <th style={{ padding: 9 }}>Специализация</th>
                <th style={{ padding: 9, textAlign: 'center' }}>Единиц оборудования</th>
              </tr>
            </thead>
            <tbody>
              {WORKSHOPS_LIST.map((w) => {
                const eqCount = equipments.filter((e) => e.workshop_name === w.name).length;
                return (
                  <tr key={w.id} style={{ borderBottom: '1px solid #f1f5f9' }}>
                    <td style={{ padding: 8, fontWeight: 700 }}>{w.code}</td>
                    <td style={{ padding: 8 }}>{w.name}</td>
                    <td style={{ padding: 8 }}>{w.head}</td>
                    <td style={{ padding: 8 }}>{w.profile}</td>
                    <td style={{ padding: 8, textAlign: 'center', fontWeight: 700 }}>{eqCount}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

