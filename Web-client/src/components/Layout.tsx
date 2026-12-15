import React, { useEffect, useRef, useState } from 'react';
import { API_BASE_URL, api } from '../api/client';

export type NavSection =
  | 'dashboard'
  | 'analytics'
  | 'orders'
  | 'equipment'
  | 'schedule'
  | 'dictionaries'
  | 'reports'
  | 'users';

export interface ToastItem {
  id: number;
  type: 'success' | 'error' | 'warning' | 'info';
  message: string;
}

interface LayoutProps {
  activeSection: NavSection;
  onNavigate: (section: NavSection, payload?: any) => void;
  user: any;
  onLogout: () => void;
  onSyncTrigger: () => void;
  children: React.ReactNode;
}

const MENU_ITEMS: { id: NavSection; label: string; short: string; group: string }[] = [
  { id: 'dashboard', label: 'Дашборд', short: 'ДШ', group: 'Мониторинг' },
  { id: 'analytics', label: 'Аналитика', short: 'АН', group: 'Мониторинг' },
  { id: 'orders', label: 'Заявки', short: 'ЗВ', group: 'Операционный контур' },
  { id: 'equipment', label: 'Оборудование', short: 'ОБ', group: 'Операционный контур' },
  { id: 'schedule', label: 'График ТО', short: 'ТО', group: 'Операционный контур' },
  { id: 'dictionaries', label: 'Справочники', short: 'СП', group: 'Администрирование' },
  { id: 'reports', label: 'Отчёты', short: 'ОТ', group: 'Администрирование' },
  { id: 'users', label: 'Пользователи', short: 'ПЛ', group: 'Администрирование' },
];

const RECONNECT_DELAYS =[1000, 2000, 5000, 10000];

export function Layout({
  activeSection,
  onNavigate,
  user,
  onLogout,
  onSyncTrigger,
  children,
}: LayoutProps) {
  // Сворачивание бокового меню (на экранах <= 1100px автоматически сворачивается)
  const [collapsed, setCollapsed] = useState<boolean>(() => window.innerWidth <= 1100);

  // Состояние SSE-соединения и счетчик попыток переподключения (1, 2, 5, 10 сек)
  const [isConnected, setIsConnected] = useState(false);
  const retryStepRef = useRef(0);

  // Toast-уведомления
  const [toasts, setToasts] = useState<ToastItem[]>([]);

  // Глобальный поиск
  const [globalQuery, setGlobalQuery] = useState('');
  const [searchResults, setSearchResults] = useState<{ type: string; title: string; subtitle: string; section: NavSection; item?: any }[]>([]);
  const [showSearchDropdown, setShowSearchDropdown] = useState(false);

  // Уведомления (просроченные заявки, дефицит материалов, просроченное ТО)
  const [notifications, setNotifications] = useState<{ id: string; title: string; section: NavSection; severity: 'red' | 'amber' }[]>([]);
  const [showNotifDropdown, setShowNotifDropdown] = useState(false);

  // Подписка на глобальные Toast-события из client.ts и компонентов
  useEffect(() => {
    const handler = (e: Event) => {
      const custom = e as CustomEvent<{ type: ToastItem['type']; message: string }>;
      const id = Date.now() + Math.random();
      setToasts((prev) => [...prev, { id, type: custom.detail.type, message: custom.detail.message }]);
      setTimeout(() => {
        setToasts((prev) => prev.filter((t) => t.id !== id));
      }, 3500);
    };
    window.addEventListener('app-toast', handler);
    return () => window.removeEventListener('app-toast', handler);
  }, []);

  // Подключение к SSE (/api/events/stream) с экспоненциальным переподключением 1-2-5-10с
  useEffect(() => {
    let es: EventSource | null = null;
    let reconnectTimer: number;
    let isMounted = true;

    const connectSse = () => {
      if (!isMounted) return;
      es = new EventSource(`${API_BASE_URL}/api/events/stream`);

      es.onopen = () => {
        if (!isMounted) return;
        setIsConnected(true);
        retryStepRef.current = 0;
      };

      es.onmessage = (event) => {
        if (!isMounted) return;
        try {
          const data = JSON.parse(event.data);
          if (data.type === 'sync') {
            onSyncTrigger();
          }
        } catch {
          // Игнорируем не-JSON heartbeat
        }
      };

      es.onerror = () => {
        if (!isMounted) return;
        setIsConnected(false);
        es?.close();
        const delay = RECONNECT_DELAYS[Math.min(retryStepRef.current, RECONNECT_DELAYS.length - 1)];
        retryStepRef.current += 1;
        reconnectTimer = window.setTimeout(connectSse, delay);
      };
    };

    connectSse();
    return () => {
      isMounted = false;
      es?.close();
      clearTimeout(reconnectTimer);
    };
  }, [onSyncTrigger]);

  // Загрузка списка уведомлений о нарушениях (просроченные заявки и дефицит материалов)
  useEffect(() => {
    const loadNotifications = async () => {
      try {
        const [woRes, matRes, schedRes] = await Promise.all([
          api.get('/api/work-orders', { params: { pageSize: 100 } }),
          api.get('/api/materials'),
          api.get('/api/schedule/overdue'),
        ]);
        const list: typeof notifications = [];
        const orders = woRes.data?.data?.items || [];
        orders
          .filter((o: any) => new Date(o.plannedEnd) < new Date() && !['выполнена', 'закрыта', 'отменена'].includes(o.status))
          .forEach((o: any) => {
            list.push({
              id: `wo-${o.id}`,
              title: `Просрочена заявка ${o.orderNumber} (${o.equipment_name})`,
              section: 'orders',
              severity: 'red',
            });
          });

        (schedRes.data?.data || []).forEach((s: any) => {
          list.push({
            id: `sc-${s.id}`,
            title: `Просрочено плановое ТО #${s.id}`,
            section: 'schedule',
            severity: 'red',
          });
        });

        (matRes.data?.data || [])
          .filter((m: any) => m.is_low_stock)
          .forEach((m: any) => {
            list.push({
              id: `mat-${m.id}`,
              title: `Дефицит на складе: ${m.materialName} (${m.stockQuantity} ${m.unit})`,
              section: 'dictionaries',
              severity: 'amber',
            });
          });

        setNotifications(list);
      } catch {
        // Ошибки уже логируются интерцептором
      }
    };
    loadNotifications();
  }, [activeSection]);

  // Глобальный поиск по заявкам, оборудованию и бригадам
  useEffect(() => {
    const q = globalQuery.trim().toLowerCase();
    if (q.length < 2) {
      setSearchResults([]);
      return;
    }

    const timer = setTimeout(async () => {
      try {
        const [woRes, eqRes, brRes] = await Promise.all([
          api.get('/api/work-orders', { params: { search: globalQuery, pageSize: 5 } }),
          api.get('/api/equipment', { params: { search: globalQuery, pageSize: 5 } }),
          api.get('/api/brigades'),
        ]);

        const found: typeof searchResults = [];
        (woRes.data?.data?.items || []).forEach((w: any) =>
          found.push({
            type: 'Заявка',
            title: `${w.orderNumber} — ${w.equipment_name}`,
            subtitle: `Статус: ${w.status} | Приоритет: ${w.priority}`,
            section: 'orders',
            item: w,
          })
        );
        (eqRes.data?.data?.items || []).forEach((e: any) =>
          found.push({
            type: 'Оборудование',
            title: `${e.inventoryNumber} — ${e.equipmentName}`,
            subtitle: `${e.workshop_name} | Статус: ${e.status}`,
            section: 'equipment',
            item: e,
          })
        );
        (brRes.data?.data || [])
          .filter((b: any) => b.brigadeName.toLowerCase().includes(q) || b.specialization.toLowerCase().includes(q))
          .forEach((b: any) =>
            found.push({
              type: 'Бригада',
              title: b.brigadeName,
              subtitle: `Специализация: ${b.specialization}`,
              section: 'dictionaries',
            })
          );

        setSearchResults(found);
        setShowSearchDropdown(true);
      } catch {
        // Игнорируем
      }
    }, 250);

    return () => clearTimeout(timer);
  }, [globalQuery]);

  return (
    <div style={{ display: 'flex', minHeight: '100vh', background: '#f8fafc', fontFamily: 'sans-serif', color: '#0f172a' }}>
            {/* Сворачиваемое боковое меню (8 разделов с группировкой) */}
      <aside
        style={{
          width: collapsed ? 68 : 235,
          background: '#0f172a',
          color: '#e2e8f0',
          display: 'flex',
          flexDirection: 'column',
          transition: 'width 0.2s ease',
          flexShrink: 0,
        }}
      >
        <div
          style={{
            height: 56,
            padding: '0 14px',
            display: 'flex',
            alignItems: 'center',
            justifyContent: collapsed ? 'center' : 'space-between',
            borderBottom: '1px solid #1e293b',
          }}
        >
          {!collapsed && <strong style={{ fontSize: 16, color: '#fff' }}>ИС «ТОиР-Проф»</strong>}
          <button
            onClick={() => setCollapsed(!collapsed)}
            title={collapsed ? 'Развернуть меню' : 'Свернуть меню'}
            style={{
              background: '#1e293b',
              color: '#fff',
              border: 'none',
              borderRadius: 6,
              padding: '6px 10px',
              cursor: 'pointer',
              fontWeight: 700,
            }}
          >
            {collapsed ? '»' : '«'}
          </button>
        </div>

        <nav style={{ flex: 1, padding: '10px 8px', display: 'flex', flexDirection: 'column', gap: 4 }}>
          {MENU_ITEMS.map((item, idx) => {
            const isActive = activeSection === item.id;
            const showGroup = !collapsed && (idx === 0 || MENU_ITEMS[idx - 1].group !== item.group);
            return (
              <React.Fragment key={item.id}>
                {showGroup && (
                  <div style={{ fontSize: 11, textTransform: 'uppercase', color: '#64748b', padding: '10px 10px 4px', fontWeight: 700 }}>
                    {item.group}
                  </div>
                )}
                <button
                  onClick={() => onNavigate(item.id)}
                  title={item.label}
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: collapsed ? 'center' : 'flex-start',
                    gap: 10,
                    padding: '10px 12px',
                    borderRadius: 8,
                    border: 'none',
                    cursor: 'pointer',
                    background: isActive ? '#2563eb' : 'transparent',
                    color: isActive ? '#fff' : '#cbd5e1',
                    fontWeight: isActive ? 700 : 500,
                    fontSize: 14,
                    textAlign: 'left',
                  }}
                >
                  <span
                    style={{
                      width: 26,
                      height: 26,
                      borderRadius: 6,
                      background: isActive ? 'rgba(255,255,255,0.2)' : '#1e293b',
                      display: 'inline-flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      fontSize: 11,
                      fontWeight: 700,
                      flexShrink: 0,
                    }}
                  >
                    {item.short}
                  </span>
                  {!collapsed && <span>{item.label}</span>}
                </button>
              </React.Fragment>
            );
          })}
        </nav>
      </aside>

      {/* Правая область: верхняя панель + рабочее окно */}
      <div style={{ flex: 1, display: 'flex', flexDirection: 'column', minWidth: 0 }}>
        {/* Верхняя панель с глобальным поиском, индикатором SSE, уведомлениями и профилем */}
        <div
          style={{
            height: 56,
            background: '#ffffff',
            borderBottom: '1px solid #e2e8f0',
            padding: '0 20px',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 16,
          }}
        >
          {/* Глобальный поиск */}
          <div style={{ position: 'relative', flex: 1, maxWidth: 420 }}>
            <input
              value={globalQuery}
              onChange={(e) => setGlobalQuery(e.target.value)}
              onFocus={() => searchResults.length > 0 && setShowSearchDropdown(true)}
              placeholder="Глобальный поиск: № заявки, инв. № станка, бригада..."
              style={{
                width: '100%',
                padding: '7px 12px',
                borderRadius: 8,
                border: '1px solid #cbd5e1',
                fontSize: 13,
                boxSizing: 'border-box',
              }}
            />
            {showSearchDropdown && searchResults.length > 0 && (
              <div
                style={{
                  position: 'absolute',
                  top: 38,
                  left: 0,
                  right: 0,
                  background: '#fff',
                  border: '1px solid #cbd5e1',
                  borderRadius: 8,
                  boxShadow: '0 10px 25px rgba(0,0,0,0.12)',
                  zIndex: 50,
                  maxHeight: 300,
                  overflowY: 'auto',
                }}
              >
                {searchResults.map((res, i) => (
                  <div
                    key={i}
                    onClick={() => {
                      setShowSearchDropdown(false);
                      setGlobalQuery('');
                      onNavigate(res.section, res.item);
                    }}
                    style={{
                      padding: '8px 12px',
                      borderBottom: '1px solid #f1f5f9',
                      cursor: 'pointer',
                    }}
                  >
                    <div style={{ fontSize: 11, color: '#2563eb', fontWeight: 700 }}>{res.type}</div>
                    <div style={{ fontSize: 13, fontWeight: 600 }}>{res.title}</div>
                    <div style={{ fontSize: 12, color: '#64748b' }}>{res.subtitle}</div>
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* Правая группа: статус SSE, колокольчик уведомлений, профиль и выход */}
          <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
            <span
              style={{
                padding: '4px 10px',
                borderRadius: 12,
                fontSize: 12,
                fontWeight: 600,
                color: '#fff',
                background: isConnected ? '#16a34a' : '#dc2626',
                whiteSpace: 'nowrap',
              }}
            >
              {isConnected ? '● SSE: В сети' : '● Переподключение (1-10с)...'}
            </span>

            {/* Счетчик уведомлений */}
            <div style={{ position: 'relative' }}>
              <button
                onClick={() => setShowNotifDropdown(!showNotifDropdown)}
                style={{
                  background: '#f1f5f9',
                  border: '1px solid #cbd5e1',
                  borderRadius: 8,
                  padding: '6px 10px',
                  cursor: 'pointer',
                  fontSize: 13,
                  fontWeight: 600,
                  display: 'flex',
                  alignItems: 'center',
                  gap: 6,
                }}
              >
                <span>Уведомления</span>
                <span
                  style={{
                    background: notifications.length > 0 ? '#dc2626' : '#64748b',
                    color: '#fff',
                    borderRadius: 10,
                    padding: '1px 7px',
                    fontSize: 11,
                  }}
                >
                  {notifications.length}
                </span>
              </button>

              {showNotifDropdown && (
                <div
                  style={{
                    position: 'absolute',
                    right: 0,
                    top: 40,
                    width: 340,
                    background: '#fff',
                    border: '1px solid #cbd5e1',
                    borderRadius: 8,
                    boxShadow: '0 10px 25px rgba(0,0,0,0.15)',
                    zIndex: 50,
                    maxHeight: 320,
                    overflowY: 'auto',
                  }}
                >
                  <div style={{ padding: '10px 12px', fontWeight: 700, borderBottom: '1px solid #e2e8f0', fontSize: 13 }}>
                    Оперативные оповещения ({notifications.length})
                  </div>
                  {notifications.length === 0 ? (
                    <div style={{ padding: 14, color: '#64748b', fontSize: 13 }}>Нарушений и дефицита не обнаружено</div>
                  ) : (
                    notifications.map((n) => (
                      <div
                        key={n.id}
                        onClick={() => {
                          setShowNotifDropdown(false);
                          onNavigate(n.section);
                        }}
                        style={{
                          padding: '9px 12px',
                          borderBottom: '1px solid #f1f5f9',
                          cursor: 'pointer',
                          fontSize: 12,
                          borderLeft: `4px solid ${n.severity === 'red' ? '#dc2626' : '#d97706'}`,
                        }}
                      >
                        {n.title}
                      </div>
                    ))
                  )}
                </div>
              )}
            </div>

            <span style={{ fontSize: 13, fontWeight: 600, whiteSpace: 'nowrap' }}>
              {user?.full_name} ({user?.role_name})
            </span>

            <button
              onClick={onLogout}
              style={{
                background: '#dc2626',
                color: '#fff',
                border: 'none',
                padding: '6px 12px',
                borderRadius: 6,
                cursor: 'pointer',
                fontSize: 13,
                                fontWeight: 600,
              }}
            >
              Выйти
            </button>
          </div>
        </div>

        {/* Основная рабочая область выбранного раздела */}
        <main
          id="portal-page-root"
          style={{
            flex: 1,
            padding: 20,
            maxWidth: 1440,
            width: '100%',
            margin: '0 auto',
            boxSizing: 'border-box',
          }}
        >
          {children}
        </main>
      </div>

      {/* Всплывающие Toast-уведомления в правом нижнем углу */}
      <div
        style={{
          position: 'fixed',
          bottom: 20,
          right: 20,
          display: 'flex',
          flexDirection: 'column',
          gap: 8,
          zIndex: 100,
        }}
      >
        {toasts.map((t) => {
          const bg =
            t.type === 'success'
              ? '#16a34a'
              : t.type === 'warning'
              ? '#d97706'
              : t.type === 'error'
              ? '#dc2626'
              : '#2563eb';
          return (
            <div
              key={t.id}
              style={{
                background: bg,
                color: '#fff',
                padding: '10px 16px',
                borderRadius: 8,
                boxShadow: '0 6px 16px rgba(0,0,0,0.18)',
                fontSize: 13,
                fontWeight: 600,
                maxWidth: 360,
              }}
            >
              {t.message}
            </div>
          );
        })}
      </div>
    </div>
  );
}
