INSERT INTO WORKSHOPS (workshop_name, head_name) VALUES ('Механосборочный цех (МСЦ)', 'Смирнов А.В.');
INSERT INTO WORKSHOPS (workshop_name, head_name) VALUES ('Сварочно-термический цех (СТЦ)', 'Козлов Д.П.');
INSERT INTO WORKSHOPS (workshop_name, head_name) VALUES ('Электротехнический цех (ЭТЦ)', 'Никифоров С.В.');

INSERT INTO ROLES (code, role_name) VALUES ('admin', 'Администратор');
INSERT INTO ROLES (code, role_name) VALUES ('director', 'Руководитель');
INSERT INTO ROLES (code, role_name) VALUES ('engineer', 'Инженер по ТОиР');
INSERT INTO ROLES (code, role_name) VALUES ('master', 'Мастер цеха');
INSERT INTO ROLES (code, role_name) VALUES ('worker', 'Член бригады');

INSERT INTO BRIGADES (code, brigade_name, specialization, workshop_id) VALUES ('BR-01', 'Бригада №1', 'Механики-ремонтники', 1);
INSERT INTO BRIGADES (code, brigade_name, specialization, workshop_id) VALUES ('BR-02', 'Бригада №2', 'Электрики-сварщики', 2);
INSERT INTO BRIGADES (code, brigade_name, specialization, workshop_id) VALUES ('BR-03', 'Бригада №3', 'Электромонтёры-схемщики', 3);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('admin@pmz.ru', '+79000000001', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Администраторов', 'Иван', 'Петрович', 1, NULL, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('egorov@pmz.ru', '+79000000002', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Егоров', 'Александр', 'Александрович', 2, NULL, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('gromov@pmz.ru', '+79000000003', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Громов', 'Виктор', 'Викторович', 2, NULL, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('belov@pmz.ru', '+79000000004', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Белов', 'Игорь', 'Алексеевич', 3, NULL, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('zaitsev@pmz.ru', '+79000000005', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Зайцев', 'Павел', 'Николаевич', 3, NULL, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('ivanov@pmz.ru', '+79000000006', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Иванов', 'Иван', 'Иванович', 4, 1, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('petrov@pmz.ru', '+79000000007', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Петров', 'Пётр', 'Петрович', 4, 2, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('sidorov@pmz.ru', '+79000000008', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Сидоров', 'Сергей', 'Сергеевич', 4, 3, NULL);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('worker1@pmz.ru', '+79000000009', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Кузнецов', 'Олег', 'Дмитриевич', 5, 1, 1);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('worker2@pmz.ru', '+79000000010', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Морозов', 'Андрей', 'Сергеевич', 5, 2, 2);

INSERT INTO USERS (email, phone, password_hash, surname, first_name, patronymic, role_id, workshop_id, brigade_id)
VALUES ('worker3@pmz.ru', '+79000000011', '$2a$11$rQ9wX8y7z6v5u4t3s2r1qO9eG8v7b6n5m4k3j2h1g0f9d8s7a6q5w', 'Волков', 'Денис', 'Игоревич', 5, 3, 3);

INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-001', 'Токарно-винторезный станок', '16К20', '2018-03-15', '2018-03-20', 'в работе', 1);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-002', 'Вертикально-фрезерный станок', '6Р13Ф3', '2019-07-20', '2019-07-25', 'в работе', 1);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-003', 'Горизонтально-расточной станок', '2М614', '2017-11-10', '2017-11-15', 'в работе', 1);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-004', 'Круглошлифовальный станок', '3У131М', '2020-04-05', '2020-04-10', 'в работе', 1);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-005', 'Координатно-расточной станок', '2Е450', '2016-09-12', '2016-09-18', 'в ремонте', 1);

INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-006', 'Сварочный автомат', 'АДФ-1000', '2019-02-02', '2019-02-05', 'в работе', 2);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-007', 'Полуавтомат сварочный', 'ПДГ-500', '2020-05-15', '2020-05-20', 'в работе', 2);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-008', 'Печь муфельная', 'СНОЛ-1,6.2,5.2,5/9', '2018-08-10', '2018-08-15', 'в работе', 2);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-009', 'Установка ТВЧ-закалки', 'УЗТ-100', '2017-11-20', '2017-11-25', 'в простое', 2);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-010', 'Сварочный выпрямитель', 'ВДУ-506', '2021-09-05', '2021-09-10', 'в работе', 2);

INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-011', 'Трансформатор силовой', 'ТМ-400/10', '2016-01-15', '2016-01-20', 'в работе', 3);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-012', 'Частотный преобразователь', 'АИР-132М4', '2019-08-20', '2019-08-25', 'в работе', 3);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-013', 'Электродвигатель асинхронный', '4А250М4У3', '2020-03-10', '2020-03-15', 'в работе', 3);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-014', 'Высоковольтный вводной шкаф', 'ЯКНО-10', '2018-11-05', '2018-11-10', 'в ремонте', 3);
INSERT INTO EQUIPMENTS (inventory_number, equipment_name, equipment_model, entry_date, started_at, status, workshop_id) VALUES ('EQ-015', 'Система управления конвейером', 'SCADA-2000', '2021-12-12', '2021-12-15', 'в работе', 3);

INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('TO-1', 'Ежемесячное ТО', 30, 4.00, 'Визуальный осмотр, проверка креплений, смазка, контроль температуры и вибрации');
INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('TO-2', 'Квартальное ТО', 90, 8.00, 'Углублённая диагностика, замеры зазоров, проверка электрооборудования');
INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('TO-3', 'Полугодовое ТО', 180, 16.00, 'Полное ТО с частичной разборкой, дефектовка узлов, калибровка');
INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('TO-4', 'Годовое ТО', 365, 32.00, 'Капитальное ТО с полной разборкой, заменой изношенных деталей, испытаниями');
INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('TP', 'Текущий ремонт', NULL, 12.00, 'Устранение внезапных отказов, замена вышедших из строя узлов');
INSERT INTO MRO_TYPES (code, type_name, period_days, planned_duration_hours, description) VALUES ('KR', 'Капитальный ремонт', NULL, 80.00, 'Полное восстановление ресурса оборудования, модернизация');

INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-001', 'Масло индустриальное И-20', 'л', 200.00, 50.00, 'Склад №3', 150.00, 'ООО Нефтехимснаб');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-002', 'Смазка Литол-24', 'кг', 80.00, 20.00, 'Склад №3', 320.00, 'ООО Нефтехимснаб');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-003', 'Фильтр масляный (16К20)', 'шт', 15.00, 5.00, 'Склад №1', 650.00, 'АО Станкокомплект');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-004', 'Ремень приводной (6Р13Ф3)', 'шт', 10.00, 3.00, 'Склад №1', 1200.00, 'АО Станкокомплект');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-005', 'Подшипник 6-205', 'шт', 50.00, 15.00, 'Склад №2', 850.00, 'ООО Подшипник-Пром');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-006', 'Электрод сварочный МР-3', 'кг', 300.00, 100.00, 'Склад №4', 210.00, 'ООО СварТех');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-007', 'Провод ПВС 3х2,5', 'м', 500.00, 100.00, 'Склад №2', 95.00, 'ООО Электрокабель');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-008', 'Термопара ТХК', 'шт', 20.00, 5.00, 'Склад №2', 1450.00, 'ООО ПриборАвтоматика');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-009', 'Масло трансформаторное', 'л', 150.00, 50.00, 'Склад №3', 280.00, 'ООО Нефтехимснаб');
INSERT INTO MATERIALS (article, material_name, unit, stock_quantity, min_quantity, storage_location, unit_price, supplier) VALUES ('М-010', 'Изолента ПВХ', 'рул', 30.00, 10.00, 'Склад №2', 65.00, 'ООО Электрокабель');
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (1, 2, '2027-01-20', 'запланировано', 1);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (2, 1, '2027-01-25', 'запланировано', 1);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (6, 1, '2027-02-05', 'запланировано', 2);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (8, 2, '2027-02-15', 'запланировано', 2);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (1, 1, '2027-03-10', 'запланировано', 1);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (11, 1, '2027-03-20', 'запланировано', 3);
INSERT INTO SCHEDULE_OF_PLANNED_MRO (equipment_id, mro_type_id, planned_date, status, responsible_brigade_id) VALUES (13, 2, '2027-03-25', 'запланировано', 3)

