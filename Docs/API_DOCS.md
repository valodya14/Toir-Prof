# Документация REST API ИС «ТОиР-Проф»

**Базовый URL:** `http://localhost:5224`  
**Формат обмена данными:** `application/json; charset=utf-8`  
**Интерактивная спецификация OpenAPI / Swagger:** `http://localhost:5224/swagger`

---

## 1. Единый формат ответов и обработка ошибок

Все эндпоинты API (за исключением скачивания бинарного PDF-файла и SSE-потока) возвращают стандартизированную JSON-обёртку `ApiResponse<T>`:

```json
{
  "success": true,
  "data": { },
  "message": "Операция выполнена успешно",
  "error_code": null
}
```

| Поле | Тип | Обязательность | Описание |
| :--- | :--- | :--- | :--- |
| `success` | `boolean` | Да | Признак успешного выполнения операции (`true` / `false`) |
| `data` | `object \| array \| null` | Да | Полезная нагрузка ответа или `null` при ошибке |
| `message` | `string` | Да | Информативное сообщение о результате или причине ошибки |
| `error_code` | `string \| null` | При ошибке | Машиночитаемый код ошибки (не передаётся при `success: true`) |

### Коды HTTP-статусов и ошибок

| HTTP-код | Код ошибки (`error_code`) | Причина возникновения |
| :--- | :--- | :--- |
| `200 OK` | — | Успешное получение данных, обновление или выполнение действия |
| `201 Created` | — | Сущность успешно создана (оборудование, заявка, запись ТО, вид ТО) |
| `400 Bad Request` | `VALIDATION_ERROR`, `INSUFFICIENT_STOCK` | Ошибка валидации входных полей, нарушение CHECK-ограничений или нехватка материала на складе |
| `401 Unauthorized` | `UNAUTHORIZED` | Неверный Email/пароль, отсутствует или просрочен JWT-токен |
| `403 Forbidden` | `FORBIDDEN` | Недостаточно прав доступа по роли (RBAC) или попытка доступа к чужому цеху |
| `404 Not Found` | `NOT_FOUND` | Запрашиваемый объект (станок, заявка, материал) не найден |
| `409 Conflict` | `DUPLICATE_ENTRY`, `FK_CONSTRAINT`, `BRIGADE_BUSY`, `HAS_RELATED_RECORDS`, `ACTIVE_SCHEDULE_EXISTS` | Нарушение уникальности (`UNIQUE`), попытка удалить объект со связанными записями или конфликт расписания бригады |
| `410 Gone` | `LINK_EXPIRED` | Истёк 15-секундный срок действия временной ссылки на скачивание PDF-отчёта |
| `429 Too Many Requests` | — | Превышен лимит частоты обращений (более 100 запросов в минуту с одного клиента) |
| `500 Internal Server Error` | `INTERNAL_ERROR` | Непредвиденная внутренняя ошибка сервера |

---

## 2. Безопасность, аутентификация и разграничение прав (RBAC)

### Схема аутентификации (JWT Bearer)
1. Клиент отправляет учетные данные на `POST /api/auth/login`.
2. Сервер проверяет хеш пароля (`BCrypt`) и формирует подписанный токен **JWT (HMAC-SHA256)** сроком действия 60 минут, содержащий утверждения (`claims`): `NameIdentifier` (ID пользователя), `Email`, `Role` (код роли), `workshop_id` и `brigade_id`.
3. Все защищённые маршруты требуют заголовок:
   ```http
   Authorization: Bearer <access_token>
   ```

### Ролевая модель доступа (RBAC)

| Код роли | Наименование | Права доступа в API |
| :--- | :--- | :--- |
| `admin` | Администратор | Полный доступ ко всем эндпоинтам и справочникам |
| `engineer` | Инженер / Руководитель | Просмотр всех цехов, управление справочником видов ТО (`/api/mro-types`), планирование ТО, аналитика, отчёты |
| `master` | Мастер цеха | Доступ строго к оборудованию и заявкам **своего цеха** (`workshop_id`), создание/закрытие заявок, назначение бригад; редактирование справочников ТО запрещено (`403`) |
| `worker` | Бригадир / Слесарь | Просмотр заявок **своей бригады** (`brigade_id`), завершение работ и списание материалов (`/complete`) |

---

## 3. Справочник эндпоинтов

### 3.1. Аутентификация (`/api/auth`)

* **`POST /api/auth/login`** *(AllowAnonymous)* — вход в систему.
  * **Тело запроса:** `{ "email": "ivanov@pmz.ru", "password": "Password123!" }` (оба поля обязательны, `string`).
  * **Ответ `200 OK`:** `{ "success": true, "data": { "access_token": "eyJ...", "refresh_token": "...", "user": { "id": 2, "full_name": "Иванов С.П.", "role": "master", "workshop_id": 1 } }, "message": "Успешный вход в систему" }`
  * **Ошибки:** `400 VALIDATION_ERROR` (пустые поля), `401 UNAUTHORIZED` (неверный пароль или заблокирован).
* **`GET /api/auth/me`** *(Authorize)* — получение профиля текущего пользователя по JWT-токену (`200 OK`, `401`, `404`).

### 3.2. Оборудование (`/api/equipment`)

* **`GET /api/equipment`** — постраничный реестр оборудования.
  * **Query-параметры (опциональные):** `workshop_id` (`int`), `status` (`string`), `model` (`string`), `search` (`string` — по инв. номеру или названию), `page` (`int`, по умолчанию `1`), `pageSize` (`int`, по умолчанию `25`).
  * **Ошибки:** `403 FORBIDDEN` (попытка мастера запросить чужой `workshop_id`).
* **`GET /api/equipment/{id}`** — детальная карточка станка (`equipment`, массив `status_history`, массив `work_orders`).
* **`POST /api/equipment`** *(Roles: `master, engineer, admin`)* — регистрация новой единицы оборудования (`201 Created`).
  * **Обязательные поля:** `inventoryNumber`, `equipmentName`, `equipmentModel`, `entryDate`, `startedAt`, `status`, `workshopId`.
* **`PUT /api/equipment/{id}`** *(Roles: `master, engineer, admin`)* — обновление карточки оборудования с автоматической записью смены статуса в `EquipmentStatusHistory` (`200 OK`).
* **`DELETE /api/equipment/{id}`** *(Roles: `master, engineer, admin`)* — удаление станка (`200 OK`, `409 HAS_RELATED_RECORDS` при наличии заявок или записей ТО).

### 3.3. Заявки на ремонт (`/api/work-orders`)

* **`GET /api/work-orders`** — реестр заявок с фильтрацией.
  * **Query-параметры:** `workshop_id`, `status`, `priority`, `type`, `date_from`, `date_to`, `search`, `page`, `pageSize`.
* **`GET /api/work-orders/{id}`** — детальная карточка заявки, списанные материалы (`workOrderMaterials`) и хронология статусов (`timeline` из `AuditLogs`).
* **`POST /api/work-orders`** *(Roles: `master, engineer, admin`)* — создание заявки с автогенерацией номера `Z-YYYY-XXXX` (`201 Created`).
  * **Правило валидации:** при `orderType == "аварийная"` поле `failureReason` обязательно (иначе `400 VALIDATION_ERROR`).
* **`POST /api/work-orders/{id}/assign`** *(Roles: `master, engineer, admin`)* — назначение бригады (`{ "brigadeId": 1 }`).
  * **Проверка конфликтов:** если бригада занята на другой активной заявке в пересекающийся интервал `[plannedStart, plannedEnd]`, возвращается `409 BRIGADE_BUSY`.
* **`POST /api/work-orders/{id}/complete`** *(Roles: `master, worker, admin`)* — завершение работ и транзакционное списание материалов.
  * **Пример запроса:**
    ```json
    {
      "completionReport": "Заменены подшипники шпинделя, проведена обкатка",
      "materials": [
        { "materialId": 1, "quantity": 2, "comment": "Списано при закрытии работ" }
      ]
    }
    ```
  * **Ошибки:** `400 INSUFFICIENT_STOCK` (если запрашиваемое количество превышает остаток на складе).
* **`POST /api/work-orders/{id}/close`** *(Roles: `master, admin`)* — окончательное закрытие заявки мастером, расчёт `downtimeHours`, возврат станка в статус `"в работе"` и отметка пункта графика ТО как `"выполнено"`.

### 3.4. График планового ТО и справочники (`/api/schedule`, `/api/mro-types`, `/api/brigades`, `/api/materials`)

* **`GET /api/schedule`** — список записей графика ТО (параметры: `workshop_id`, `date_from`, `date_to`), вычисляет флаги `is_overdue` и `is_upcoming`.
* **`GET /api/schedule/upcoming?days=7`** — предстоящие работы по ТО на ближайшие `days` дней.
* **`GET /api/schedule/overdue`** — просроченные записи графика ТО.
* **`POST /api/schedule`** *(Roles: `engineer, master, admin`)* — добавление плановой записи ТО (`201 Created`).
* **`POST /api/schedule/{id}/create-order`** *(Roles: `engineer, master, admin`)* — формирование плановой заявки из записи графика ТО с переводом графика в статус `"назначено"` (`201 Created`).
* **`GET /api/mro-types`**, **`POST /api/mro-types`**, **`PUT /api/mro-types/{id}`**, **`PATCH /api/mro-types/{id}/deactivate`** — управление видами ТО (деактивация блокируется с кодом `409 ACTIVE_SCHEDULE_EXISTS`, если есть активные записи в графике).
* **`GET /api/brigades`** — справочник ремонтных бригад.
* **`GET /api/materials`** — складской реестр материалов с признаком дефицита `is_low_stock`.

### 3.5. Аналитика, отчёты и real-time события (`/api/analytics`, `/api/reports`, `/api/events`)

* **`GET /api/analytics/dashboard-summary`** — сводные KPI (`total_equipment`, `in_repair_equipment`, `active_orders`, `completed_orders`, `overdue_orders`, `today_orders`, `total_downtime_hours`, `avg_completion_hours`, `mro_completion_percent`).
* **`GET /api/analytics/charts?workshop_id=&period=month`** — агрегаты для диаграмм (`equipment_by_status`, `orders_by_workshop`, `orders_by_type`).
* **`GET /api/analytics/downtime-dynamics?date_from=&date_to=`** — временной ряд простоев (`dynamics`), `top_equipment_downtime` и `brigade_rating`.
* **`POST /api/reports/export`** — генерация PDF-отчёта и выдача временной одноразовой ссылки (`expires_in_seconds: 15`).
* **`GET /api/reports/download/{token}`** — скачивание PDF-файла (`200 OK` до 15 секунд, `410 LINK_EXPIRED` после истечения).
* **`GET /api/events/stream`** — поток Server-Sent Events (`text/event-stream`) для синхронизации веб-клиента в реальном времени.

