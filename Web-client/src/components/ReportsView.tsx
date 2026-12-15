import { useState } from 'react';
import { api, emitToast } from '../api/client';
import { exportElementToPdf, exportRowsToCsv } from '../utils/exportUtils';

export function ReportsView() {
  const [reportType, setReportType] = useState('orders');
  const [workshopId, setWorkshopId] = useState('');
  const [dateFrom, setDateFrom] = useState(() => new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10));
  const [dateTo, setDateTo] = useState(() => new Date().toISOString().slice(0, 10));
  const [rows, setRows] = useState<any[]>([]);

  const generatePreview = async () => {
    try {
      if (reportType === 'orders') {
        const res = await api.get('/api/work-orders', { params: { workshop_id: workshopId || undefined, pageSize: 100 } });
        setRows(res.data.data?.items || []);
      } else if (reportType === 'downtime') {
        const res = await api.get('/api/analytics/downtime-dynamics', { params: { date_from: dateFrom, date_to: dateTo } });
        setRows(res.data.data?.top_equipment_downtime || []);
      } else if (reportType === 'materials') {
        const res = await api.get('/api/materials');
        setRows(res.data.data || []);
      } else {
        const res = await api.get('/api/schedule', { params: { workshop_id: workshopId || undefined } });
        setRows(res.data.data || []);
      }
      emitToast('success', 'Отчёт сформирован');
    } catch {
      // Обработано в client.ts
    }
  };

  const handleServerPdf = async () => {
    try {
      const res = await api.post('/api/reports/export', {
        reportType,
        workshopId: workshopId ? Number(workshopId) : null,
        dateFrom: new Date(dateFrom).toISOString(),
        dateTo: new Date(dateTo).toISOString(),
      });
      window.open(res.data.data.download_url, '_blank');
      emitToast('info', 'PDF сформирован (ссылка активна 15 секунд)');
    } catch {
      // Обработано в client.ts
    }
  };

  return (
    <div>
      <h2 style={{ margin: '0 0 14px', fontSize: 20 }}>Формирование и экспорт отчётов</h2>

      <div style={{ background: '#fff', padding: 16, borderRadius: 10, marginBottom: 16, display: 'flex', flexWrap: 'wrap', gap: 10, alignItems: 'center', boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <select value={reportType} onChange={(e) => setReportType(e.target.value)} style={{ padding: 8, borderRadius: 6 }}>
          {[
            { v: 'orders', l: '1. Реестр заявок на ремонт' },
            { v: 'downtime', l: '2. Анализ простоев оборудования' },
            { v: 'materials', l: '3. Остатки и расход материалов' },
            { v: 'schedule', l: '4. Выполнение графика ТО' },
          ].map((o) => <option key={o.v} value={o.v}>{o.l}</option>)}
        </select>

        <select value={workshopId} onChange={(e) => setWorkshopId(e.target.value)} style={{ padding: 8, borderRadius: 6 }}>
          {[{ v: '', l: 'Все цеха' }, { v: '1', l: 'МСЦ' }, { v: '2', l: 'СТЦ' }, { v: '3', l: 'ЭТЦ' }].map((o) => (
            <option key={o.v} value={o.v}>{o.l}</option>
          ))}
        </select>

        <input type="date" value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} style={{ padding: 7 }} />
        <input type="date" value={dateTo} onChange={(e) => setDateTo(e.target.value)} style={{ padding: 7 }} />

        <button onClick={generatePreview} style={{ padding: '8px 14px', background: '#2563eb', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Сформировать
        </button>
        <button onClick={() => exportRowsToCsv(rows, `report_${reportType}.csv`)} style={{ padding: '8px 14px', background: '#16a34a', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Экспорт Excel (CSV)
        </button>
        <button onClick={() => exportElementToPdf('report-preview-box', `Отчёт_${reportType}`)} style={{ padding: '8px 14px', background: '#7c3aed', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          Экспорт PDF
        </button>
        <button onClick={handleServerPdf} style={{ padding: '8px 14px', background: '#dc2626', color: '#fff', border: 'none', borderRadius: 6, cursor: 'pointer', fontWeight: 600 }}>
          PDF API (15 сек)
        </button>
      </div>

      <div id="report-preview-box" style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)', overflowX: 'auto' }}>
        {rows.length === 0 ? (
          <div style={{ color: '#64748b', fontSize: 14 }}>Выберите параметры и нажмите «Сформировать» для предпросмотра отчёта.</div>
        ) : (
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 12 }}>
            <thead>
              <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                {Object.keys(rows[0]).slice(0, 7).map((k) => <th key={k} style={{ padding: 8 }}>{k}</th>)}
              </tr>
            </thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={i} style={{ borderBottom: '1px solid #f1f5f9' }}>
                  {Object.keys(rows[0]).slice(0, 7).map((k) => <td key={k} style={{ padding: 8 }}>{String(r[k] ?? '—')}</td>)}
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
