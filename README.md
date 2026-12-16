# ИС «ТОиР-Проф» — Информационная система технического обслуживания и ремонта оборудования

Программный комплекс предназначен для автоматизации учёта парка промышленного оборудования, планирования и контроля проведения планово-предупредительных ремонтов (ППР/ТО), управления заявками на ремонт, складского учёта запасных частей и аналитики простоев на предприятии (АО «ПМЗ»).

## Архитектура решения

Система построена по трёхзвенной архитектуре:
1. **База данных (`Ред База Данных` / Firebird):** реляционная БД в 3НФ с ограничениями целостности (`UNIQUE`, `CHECK`, `ON DELETE RESTRICT/CASCADE`), триггерами контроля статусов/хронологии и хранимыми процедурами аналитики.
2. **Серверная часть (`API` — ASP.NET Core 10, C#):** REST API с JWT-аутентификацией, ролевой моделью доступа (RBAC), ограничением частоты запросов (Rate Limiting), транзакционным списанием материалов и потоком событий реального времени (SSE).
3. **Клиентские приложения:**
   * **Настольное приложение (`DesktopApp` — C#, Avalonia UI):** нативное кроссплатформенное АРМ Мастера цеха с поддержкой офлайн-черновиков, автоблокировкой при бездействии (15 сек) и локальным логированием.
   * **Веб-портал (`Web-client` — React, TypeScript, Vite):** аналитический SPA-портал руководителя и инженера с real-time обновлением через SSE, интерактивными графиками и экспортом отчётов (PNG, CSV, PDF).

## Структура репозитория

```text
├── API/                  # Серверное приложение REST API (ASP.NET Core)
│   ├── Controllers/      # Контроллеры (Auth, Equipment, WorkOrders, Schedule, Analytics, Reports, Events)
│   ├── Entities/         # Сущности и DbContext Entity Framework Core
│   ├── Models/           # Унифицированная модель ответа ApiResponse<T>
│   └── wwwroot/          # Собранная статика веб-портала
├── DesktopApp/           # Настольный клиент (Avalonia UI, MVVM)
│   ├── Services/         # ApiClient, WorkOrderCalculator (бизнес-расчёты и валидация)
│   ├── ViewModels/       # MainViewModel
│   └── Views/            # MainWindow.axaml
├── DesktopApp.Tests/     # Модульные тесты (xUnit, структура AAA)
├── Web-client/           # Веб-портал (React + TypeScript + Recharts)
│   └── src/
│       ├── api/          # HTTP-клиент Axios с интерцепторами ошибок
│       ├── components/   # Layout и экраны (Dashboard, Analytics, Orders, Equipment, Schedule, Dictionaries, Reports, Users)
│       └── utils/        # Утилиты экспорта в PNG, CSV и PDF
└── Вocs/                 # Документация проекта
    ├── API_DOCS.md       # Спецификация REST API
    ├── DEPLOYMENT.md     # Инструкция по развёртыванию и администрированию
    ├── USER_GUIDE.md     # Руководство пользователя (Desktop и Web)
    └── PRESENTATION.md   # Структура презентации и тезисы защиты
```

## Быстрый запуск и тестирование

* **Запуск модульных тестов:**
  ```bash
  cd DesktopApp.Tests && dotnet test --verbosity normal
  ```
* **Адрес API и Swagger UI:** `http://localhost:5224/swagger`
* **Адрес Веб-портала:** `http://localhost:5224/`
* **Тестовые учётные записи:**
  * Руководитель / Инженер: `gromov@pmz.ru` / `Password123!`
  * Мастер цеха (МСЦ): `ivanov@pmz.ru` / `Password123!`
