import { useCallback, useEffect, useState } from 'react';
import { api, emitToast } from '../api/client';

interface StaffUser {
  id: number;
  full_name: string;
  email: string;
  role_id: number;
  role_name: string;
  workshop_id: number | null;
  workshop_name: string;
  is_active: boolean;
}

export function UsersView() {
  const [users, setUsers] = useState<StaffUser[]>([]);
  const [roles, setRoles] = useState<{ id: number; roleName: string }[]>([]);
  const [workshops, setWorkshops] = useState<{ id: number; workshopName: string }[]>([]);
  const [loading, setLoading] = useState(true);

  const loadUsers = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.get('/api/users');
      const data = res.data.data;
      setUsers(data?.users || []);
      setRoles(data?.roles || []);
      setWorkshops(data?.workshops || []);
    } catch {
      // Обработано интерцептором в client.ts
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const updateUser = async (user: StaffUser, patch: Partial<{ role_id: number; workshop_id: number | null; is_active: boolean }>) => {
    const nextRoleId = patch.role_id ?? user.role_id;
    const nextWorkshopId = patch.workshop_id !== undefined ? patch.workshop_id : user.workshop_id;
    const nextActive = patch.is_active ?? user.is_active;

    try {
      await api.put(`/api/users/${user.id}`, {
        roleId: nextRoleId,
        workshopId: nextWorkshopId,
        isActive: nextActive,
      });
      emitToast('success', `Данные пользователя ${user.full_name} сохранены в БД`);
      await loadUsers();
    } catch {
      // Ошибка (например, 403) отобразится через Toast из client.ts
    }
  };

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
        <h2 style={{ margin: 0, fontSize: 20 }}>Управление пользователями и ролями</h2>
        <button onClick={loadUsers} style={{ padding: '6px 12px', borderRadius: 6, border: '1px solid #cbd5e1', cursor: 'pointer', background: '#fff' }}>
          {loading ? 'Загрузка...' : '↻ Обновить'}
        </button>
      </div>

      <div style={{ background: '#fff', padding: 16, borderRadius: 10, boxShadow: '0 1px 4px rgba(0,0,0,0.05)' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
          <thead>
            <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
              <th style={{ padding: 10 }}>ФИО сотрудника</th>
              <th style={{ padding: 10 }}>Email</th>
              <th style={{ padding: 10 }}>Роль доступа</th>
              <th style={{ padding: 10 }}>Подразделение (цех)</th>
              <th style={{ padding: 10 }}>Статус</th>
              <th style={{ padding: 10 }}>Управление</th>
            </tr>
          </thead>
          <tbody>
            {users.map((u) => (
              <tr key={u.id} style={{ borderBottom: '1px solid #f1f5f9', opacity: u.is_active ? 1 : 0.6 }}>
                <td style={{ padding: 9, fontWeight: 600 }}>{u.full_name}</td>
                <td style={{ padding: 9 }}>{u.email}</td>
                <td style={{ padding: 9 }}>
                  <select
                    value={u.role_id}
                    onChange={(e) => updateUser(u, { role_id: Number(e.target.value) })}
                    style={{ padding: 5, borderRadius: 4 }}
                  >
                    {roles.map((r) => (
                      <option key={r.id} value={r.id}>{r.roleName}</option>
                    ))}
                  </select>
                </td>
                <td style={{ padding: 9 }}>
                  <select
                    value={u.workshop_id ?? ''}
                    onChange={(e) => updateUser(u, { workshop_id: e.target.value ? Number(e.target.value) : null })}
                    style={{ padding: 5, borderRadius: 4 }}
                  >
                    <option value="">Все цеха</option>
                    {workshops.map((w) => (
                      <option key={w.id} value={w.id}>{w.workshopName}</option>
                    ))}
                  </select>
                </td>
                <td style={{ padding: 9 }}>
                  <span style={{ color: u.is_active ? '#16a34a' : '#dc2626', fontWeight: 700 }}>
                    {u.is_active ? 'Активен' : 'Заблокирован'}
                  </span>
                </td>
                <td style={{ padding: 9 }}>
                  <button
                    onClick={() => updateUser(u, { is_active: !u.is_active })}
                    style={{
                      padding: '4px 10px',
                      background: u.is_active ? '#fee2e2' : '#dcfce7',
                      color: u.is_active ? '#dc2626' : '#16a34a',
                      border: 'none',
                      borderRadius: 4,
                      cursor: 'pointer',
                      fontSize: 12,
                      fontWeight: 600,
                    }}
                  >
                    {u.is_active ? 'Заблокировать' : 'Активировать'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
