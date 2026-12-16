# Инструкция по развёртыванию и администрированию ИС «ТОиР-Проф»

## 1. Требования к программному и аппаратному окружению

### Серверная часть и база данных
* **Операционная система:** РЕД ОС 7.3 / 8.0 (или совместимый дистрибутив Linux x86_64: ALT Linux, Astra Linux).
* **СУБД:** Ред База Данных 3.0 / 5.0 (или Firebird SQL Server 3.0+ / 4.0+).
* **Среда выполнения и сборки (только при ручной сборке из исходников):** .NET SDK 9.0 / 10.0, Node.js 20.x+ и npm 10.x+.
* **Аппаратные ресурсы (минимум):** 2 vCPU, 4 ГБ ОЗУ, 10 ГБ свободного места на диске, открытые локальные TCP-порты `3050` (СУБД) и `5224` (Web API и портал).

### Рабочее место пользователя (Клиенты)
* **Desktop-клиент (`DesktopApp`):** РЕД ОС / Linux x86_64 (графическая подсистема X11 / Wayland, системные библиотеки `libX11`, `libfontconfig1`, `libice6`, `libsm6`), разрешение экрана от `1024x768`.
* **Web-портал (`Web-client`):** современный браузер (Яндекс.Браузер, Chromium, Mozilla Firefox 115+), разрешение экрана от `1024x768` до `1920x1080+`.

---

## 2. Подготовка базы данных («Ред База Данных» / Firebird)

Перед установкой приложения (как через RPM-пакет, так и из исходного кода) должна быть развёрнута база данных:

1. Убедитесь, что служба СУБД запущена и слушает порт `3050`:
   ```bash
   sudo systemctl enable --now firebird
   ```
2. Создайте каталог `/db` и настройте права доступа для пользователя `firebird`:
   ```bash
   sudo mkdir -p /db
   sudo chown -R firebird:firebird /db
   ```
3. Откройте графический инструмент администрирования **RedExpert** (входит в состав РЕД ОС / Ред База Данных) или **DBeaver**:
   * Создайте новую базу данных с путём `/db/rch2027.fdb`, кодировкой `UTF8`, пользователем `sysdba` и паролем `1`.
   * Откройте SQL-редактор созданного подключения и последовательно выполните скрипты из каталога `DB/`:
     1. **`DB/01_schema.sql`** — создание таблиц (3НФ), первичных/внешних ключей и ограничений целостности (`UNIQUE`, `CHECK`).
     2. **`DB/02_triggers_procedures.sql`** — создание триггеров контроля статусов/дат и хранимых функций/процедур.
     3. **`DB/03_seed_data.sql`** — заполнение справочников, парка оборудования, заявок и материалов тестовыми данными.
---

## 3. Вариант А. Быстрая установка из готового RPM-пакета (рекомендуемый)

В состав релиза входит автономный установочный пакет **`toir-prof-1.0.0-1.x86_64.rpm`**, который не требует предварительной установки .NET Runtime или Node.js. Пакет автоматически развёртывает сервер REST API, статику Web-портала, настольный клиент «АРМ Мастера», регистрирует системную службу `toir-api.service` и создаёт ярлык в меню приложений.

1. **Установка пакета:**
   ```bash
   sudo dnf install -y ./toir-prof-1.0.1-1.x86_64.rpm
   ```
   *(либо через утилиту `rpm`: `sudo rpm -Uvh ./toir-prof-1.0.1-1.x86_64.rpm`)*.

2. **Проверка статуса автоматически запущенной службы:**
   ```bash
   sudo systemctl status toir-api.service
   ```

3. **Обновление или удаление пакета (при необходимости):**
   ```bash
   sudo dnf remove -y toir-prof
   ```

---

## 4. Вариант Б. Ручная сборка и установка из исходного кода

### Шаг 1. Подготовка директорий и прав доступа
```bash
sudo mkdir -p /opt/toir-prof/server /opt/toir-prof/desktop
sudo chown -R $USER:$USER /opt/toir-prof
```

### Шаг 2. Сборка Web-портала и серверного REST API
1. Соберите фронтенд (`Web-client`) и скопируйте статические файлы в папку `wwwroot` сервера:
   ```bash
   cd Web-client
   npm install
   npm run build
   mkdir -p ../API/wwwroot
   cp -rf ./dist/* ../API/wwwroot/
   ```
2. Опубликуйте серверное приложение `API` как автономную сборку (`self-contained`) в `/opt/toir-prof/server`:
   ```bash
   cd ../API
   dotnet publish -c Release -r linux-x64 --self-contained true -o /opt/toir-prof/server
   chmod +x /opt/toir-prof/server/API
   ```

### Шаг 3. Настройка фоновой службы `systemd` для Web API
1. Создайте unit-файл службы `/etc/systemd/system/toir-api.service`:
   ```ini
   [Unit]
   Description=IS TOiR-Prof REST API & Web Portal
   After=network.target firebird.service

   [Service]
   Type=simple
   WorkingDirectory=/opt/toir-prof/server
   ExecStart=/opt/toir-prof/server/API
   Restart=always
   RestartSec=5
   Environment=ASPNETCORE_ENVIRONMENT=Production

   [Install]
   WantedBy=multi-user.target
   ```
2. Активируйте и запустите службу:
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable --now toir-api.service
   ```

### Шаг 4. Сборка и установка Desktop-клиента (`DesktopApp`)
```bash
cd ../DesktopApp
dotnet publish -c Release -r linux-x64 --self-contained true -o /opt/toir-prof/desktop
chmod +x /opt/toir-prof/desktop/DesktopApp
```

---

## 5. Описание конфигурации и параметров

Параметры конфигурации задаются в файле `/opt/toir-prof/server/appsettings.json` или через переменные окружения:

| Параметр / Секция | Значение по умолчанию | Назначение |
| :--- | :--- | :--- |
| `ConnectionStrings:RedDb` | `DataSource=localhost;Port=3050;Database=/db/rch2027.fdb;Username=sysdba;Password=1;Charset=UTF8;` | Строка подключения Entity Framework Core к БД Firebird / Ред База Данных |
| `Jwt:Key` | `SuperSecretKeyForToirProfChampionship2027_Min32Chars!` | Секретный ключ подписи JWT-токенов (минимум 32 символа) |
| `Jwt:Issuer` | `ToirProfApi` | Издатель JWT-токена |
| `Jwt:Audience` | `ToirProfClients` | Целевая аудитория токена (Desktop и Web клиенты) |
| `Jwt:AccessTokenMinutes` | `60` | Время жизни токена доступа в минутах |
| Сетевой порт API | `http://localhost:5224` | Локальный HTTP-порт, на котором принимаются REST-запросы и раздаётся Web-портал |
| Rate Limiting | `100 запросов / мин` | Ограничение частоты запросов на одного клиента (при превышении возвращается HTTP `429`) |
| Локальные файлы клиента | `~/.config/ToirProf/` | Каталог хранения черновиков (`draft_work_order.json`), сессии (`session.json`), настроек (`settings.json`) и логов (`error.log`) |

---

## 6. Проверка работоспособности и устранение типовых проблем

### Чек-лист проверки после развёртывания
1. **Проверка службы API:** `sudo systemctl status toir-api.service` — статус должен быть `active (running)`.
2. **Проверка Swagger UI:** откройте `http://localhost:5224/swagger` и выполните тестовый запрос `POST /api/auth/login`.
3. **Проверка Web-портала:** откройте `http://localhost:5224/` в браузере и убедитесь, что в верхней панели горит зелёный индикатор `● SSE: В сети`.
4. **Проверка Desktop-клиента:** запустите «ТОиР-Проф (АРМ Мастера)» из меню приложений (или `/opt/toir-prof/desktop/DesktopApp`) и выполните вход под учётной записью `ivanov@pmz.ru`.

### Типовые проблемы и способы их решения

| Проблема | Причина | Решение |
| :--- | :--- | :--- |
| Ошибка `Сервер недоступен` при входе в клиент | Служба `toir-api` остановлена или занят порт `5224` | Проверьте статус `sudo systemctl status toir-api`, при необходимости перезапустите `sudo systemctl restart toir-api` |
| Ошибка подключения к БД (`Unable to complete network request to host "localhost"`) | Не запущена СУБД Firebird или неверный путь к файлу `/db/rch2027.fdb` | Запустите `sudo systemctl start firebird` и проверьте права доступа к `/db/rch2027.fdb` |
| В Web-портале отображается старая версия интерфейса после обновления | Браузер загрузил закэшированный `index.html` / JS-бандл | Выполните жёсткое обновление страницы комбинацией **`Ctrl + Shift + R`** |
| Ошибка `Text file busy` при ручном обновлении `DesktopApp` | Исполняемый файл заблокирован запущенным процессом | Закройте окно приложения или выполните `pkill -f DesktopApp` перед копированием новых файлов |
| Ссылка на скачивание PDF возвращает ошибку `410 Gone` | Истёк 15-секундный срок действия временной ссылки (требование безопасности) | Нажмите кнопку экспорта PDF повторно и скачайте файл в течение 15 секунд |

