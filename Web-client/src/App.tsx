import React, { useCallback, useEffect, useState } from 'react';
import { api, emitToast } from './api/client';
import { AnalyticsView } from './components/AnalyticsView';
import { DashboardView } from './components/DashboardView';
import { DictionariesView } from './components/DictionariesView';
import { EquipmentView } from './components/EquipmentView';
import { Layout, type NavSection } from './components/Layout';
import { OrdersView } from './components/OrdersView';
import { ReportsView } from './components/ReportsView';
import { ScheduleView } from './components/ScheduleView';
import { UsersView } from './components/UsersView';

export function App() {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('toir_token'));
  const [user, setUser] = useState<any>(() => {
    const saved = localStorage.getItem('toir_user');
    return saved ? JSON.parse(saved) : null;
  });

  const [email, setEmail] = useState('gromov@pmz.ru');
  const [password, setPassword] = useState('Password123!');
  const [authError, setAuthError] = useState('');

  const [activeSection, setActiveSection] = useState<NavSection>('dashboard');
  const [navPayload, setNavPayload] = useState<any>(null);
  const [syncVersion, setSyncVersion] = useState(0);

  useEffect(() => {
    const onExpired = () => setToken(null);
    window.addEventListener('auth-expired', onExpired);
    return () => window.removeEventListener('auth-expired', onExpired);
  }, []);

  const handleNavigate = (section: NavSection, payload?: any) => {
    setNavPayload(payload || null);
    setActiveSection(section);
  };

  const handleSyncTrigger = useCallback(() => {
    setSyncVersion((v) => v + 1);
  }, []);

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
      emitToast('success', `Добро пожаловать, ${data.user?.full_name}`);
    } catch (err: any) {
      setAuthError(err.response?.data?.message || 'Ошибка входа в систему');
    }
  };

  const handleLogout = () => {
    localStorage.removeItem('toir_token');
    localStorage.removeItem('toir_user');
    setToken(null);
    setUser(null);
  };

  if (!token) {
    return (
      <div style={{ display: 'flex', height: '100vh', alignItems: 'center', justifyContent: 'center', background: '#f1f5f9', fontFamily: 'sans-serif' }}>
        <form onSubmit={handleLogin} style={{ background: '#fff', padding: 32, borderRadius: 10, width: 360, boxShadow: '0 4px 20px rgba(0,0,0,0.08)' }}>
          <h2 style={{ marginTop: 0, textAlign: 'center' }}>ИС «ТОиР-Проф» (Web)</h2>
          <p style={{ color: '#64748b', textAlign: 'center', fontSize: 14 }}>Портал управления и аналитики</p>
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
    <Layout
      activeSection={activeSection}
      onNavigate={handleNavigate}
      user={user}
      onLogout={handleLogout}
      onSyncTrigger={handleSyncTrigger}
    >
      {activeSection === 'dashboard' && <DashboardView syncVersion={syncVersion} onNavigate={handleNavigate} />}
      {activeSection === 'analytics' && <AnalyticsView syncVersion={syncVersion} onNavigate={handleNavigate} />}
      {activeSection === 'orders' && <OrdersView syncVersion={syncVersion} initialFilter={navPayload} />}
      {activeSection === 'equipment' && <EquipmentView syncVersion={syncVersion} initialFilter={navPayload} />}
      {activeSection === 'schedule' && <ScheduleView syncVersion={syncVersion} />}
      {activeSection === 'dictionaries' && <DictionariesView syncVersion={syncVersion} />}
      {activeSection === 'reports' && <ReportsView />}
      {activeSection === 'users' && <UsersView />}
    </Layout>
  );
}

export default App;
