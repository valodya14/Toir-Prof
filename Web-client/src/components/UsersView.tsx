import { useState } from 'react';
import { emitToast } from '../api/client';

interface StaffUser {
  id: number;
  fullName: string;
  email: string;
  role: string;
  workshop: string;
  active: boolean;
}

const INITIAL_USERS: StaffUser[] = [
  { id: 1, fullName: 'Громов Алексей Викторович', email: 'gromov@pmz.ru', role: 'Руководитель / Инженер', workshop: 'Все цеха', active: true },
  { id: 2, fullName: 'Иванов Сергей Петрович', email: 'ivanov@pmz.ru', role: 'Мастер цеха', workshop: 'Механосборочный цех (МСЦ)', active: true },
  { id: 3, fullName: 'Петров Дмитрий Николаевич', email: 'petrov@pmz.ru', role: 'Мастер цеха', workshop: 'Сварочно-термический цех (СТЦ)', active: true },
  { id: 4, fullName: 'Сидоров Михаил Иванович', email: 'sidorov@pmz.ru', role: 'Бригадир / Слесарь', workshop: 'Электротехнический цех (ЭТЦ)', active: true },
];

export function UsersView() {
  const [users, setUsers] = useState<StaffUser[]>(INITIAL_USERS);

  const toggleBlock = (id: number) => {
    setUsers((prev) =>
      prev.map((u) => {
        if (u.id !== id) return u;
        const next = !u.active;
        emitToast(next ? 'success' : 'warning', next ? `Учётная запись ${u.fullName} разблокирована` : `Учётная запись ${u.fullName} заблокирована`);
        return { ...u, active: next };
      })
    );
  };

  const changeRole = (id: number, role: string) => {
    setUsers((prev) => prev.map((u) => (u.id === id ? { ...u, role } : u)));
    emitToast('success', 'Роль пользователя обновлена');
  };

  return (
    <div>
      <h2 style={{ margin: '0 0 14px', fontSize: 20 }}>Управление пользователями и ролями</h2>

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
              <tr key={u.id} style={{ borderBottom: '1px solid #f1f5f9', opacity: u.active ? 1 : 0.6 }}>
                <td style={{ padding: 9, fontWeight: 600 }}>{u.fullName}</td>
                <td style={{ padding: 9 }}>{u.email}</td>
                <td style={{ padding: 9 }}>
                  <select value={u.role} onChange={(e) => changeRole(u.id, e.target.value)} style={{ padding: 5, borderRadius: 4 }}>
                    {['Руководитель / Инженер', 'Мастер цеха', 'Бригадир / Слесарь', 'Администратор'].map((r) => (
                      <option key={r} value={r}>{r}</option>
                    ))}
                  </select>
                </td>
                <td style={{ padding: 9 }}>{u.workshop}</td>
                <td style={{ padding: 9 }}>
                  <span style={{ color: u.active ? '#16a34a' : '#dc2626', fontWeight: 700 }}>
                    {u.active ? 'Активен' : 'Заблокирован'}
                  </span>
                </td>
                <td style={{ padding: 9 }}>
                  <button
                    onClick={() => toggleBlock(u.id)}
                    style={{
                      padding: '4px 10px',
                      background: u.active ? '#fee2e2' : '#dcfce7',
                      color: u.active ? '#dc2626' : '#16a34a',
                      border: 'none',
                      borderRadius: 4,
                      cursor: 'pointer',
                      fontSize: 12,
                      fontWeight: 600,
                    }}
                  >
                    {u.active ? 'Заблокировать' : 'Активировать'}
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
