CREATE EXCEPTION ex_business_rule 'Нарушение бизнес-правила системы ТОиР-Проф';

SET TERM ^ ;

CREATE TRIGGER trg_eq_prevent_reactivation FOR EQUIPMENTS
ACTIVE BEFORE UPDATE POSITION 0
AS
BEGIN
    IF (OLD.status = 'выведено из эксплуатации' AND NEW.status <> 'выведено из эксплуатации') THEN
        EXCEPTION ex_business_rule 'Запрещено изменять статус оборудования, выведенного из эксплуатации';
END^

CREATE TRIGGER trg_wo_validate_dates FOR WORK_ORDERS
ACTIVE BEFORE INSERT OR UPDATE POSITION 0
AS
BEGIN
    IF (NEW.created_at > CURRENT_TIMESTAMP) THEN
        EXCEPTION ex_business_rule 'Дата создания заявки не может быть в будущем';
    IF (NEW.planned_start < NEW.created_at OR NEW.planned_end <= NEW.planned_start) THEN
        EXCEPTION ex_business_rule 'Некорректный интервал плановых дат заявки';
    IF (NEW.actual_start IS NOT NULL AND NEW.actual_start < NEW.created_at) THEN
        EXCEPTION ex_business_rule 'Фактическое начало работ не может быть раньше создания заявки';
    IF (NEW.actual_end IS NOT NULL AND (NEW.actual_start IS NULL OR NEW.actual_end <= NEW.actual_start)) THEN
        EXCEPTION ex_business_rule 'Фактическое окончание работ должно быть позже фактического начала';
END^

CREATE FUNCTION calculate_downtime (
    p_equipment_id INTEGER,
    p_start_date TIMESTAMP,
    p_end_date TIMESTAMP
) RETURNS NUMERIC(10,2)
AS
DECLARE VARIABLE v_total_hours NUMERIC(10,2) = 0;
BEGIN
    SELECT COALESCE(SUM(
        DATEDIFF(MINUTE,
            CASE WHEN actual_start > :p_start_date THEN actual_start ELSE :p_start_date END,
            CASE WHEN COALESCE(actual_end, CURRENT_TIMESTAMP) < :p_end_date THEN COALESCE(actual_end, CURRENT_TIMESTAMP) ELSE :p_end_date END
        ) / 60.0
    ), 0)
    FROM WORK_ORDERS
    WHERE equipment_id = :p_equipment_id
      AND status IN ('в работе', 'выполнена', 'закрыта')
      AND actual_start IS NOT NULL
      AND actual_start < :p_end_date
      AND COALESCE(actual_end, CURRENT_TIMESTAMP) > :p_start_date
    INTO :v_total_hours;

    RETURN :v_total_hours;
END^

CREATE FUNCTION get_next_maintenance_date (
    p_equipment_id INTEGER,
    p_to_type_id INTEGER
) RETURNS DATE
AS
DECLARE VARIABLE v_base_date DATE;
DECLARE VARIABLE v_period_days INTEGER;
BEGIN
    SELECT period_days FROM MRO_TYPES WHERE id = :p_to_type_id INTO :v_period_days;

    SELECT MAX(CAST(wo.actual_end AS DATE))
    FROM WORK_ORDERS wo
    JOIN SCHEDULE_OF_PLANNED_MRO sch ON wo.schedule_id = sch.id
    WHERE wo.equipment_id = :p_equipment_id
      AND sch.mro_type_id = :p_to_type_id
      AND wo.status IN ('выполнена', 'закрыта')
      AND wo.actual_end IS NOT NULL
    INTO :v_base_date;

    IF (:v_base_date IS NULL) THEN
        SELECT entry_date FROM EQUIPMENTS WHERE id = :p_equipment_id INTO :v_base_date;

    RETURN DATEADD(:v_period_days DAY TO :v_base_date);
END^

CREATE PROCEDURE generate_workshop_report (
    p_workshop_id INTEGER,
    p_start_date TIMESTAMP,
    p_end_date TIMESTAMP
) RETURNS (
    total_equipment INTEGER,
    in_work_count INTEGER,
    in_repair_count INTEGER,
    in_idle_count INTEGER,
    decommissioned_count INTEGER,
    created_orders INTEGER,
    completed_orders INTEGER,
    overdue_orders INTEGER,
    total_downtime_hours NUMERIC(10,2),
    top_materials VARCHAR(500)
)
AS
BEGIN
    SELECT
        COUNT(*),
        COALESCE(SUM(CASE WHEN status = 'в работе' THEN 1 ELSE 0 END), 0),
        COALESCE(SUM(CASE WHEN status = 'в ремонте' THEN 1 ELSE 0 END), 0),
        COALESCE(SUM(CASE WHEN status = 'в простое' THEN 1 ELSE 0 END), 0),
        COALESCE(SUM(CASE WHEN status = 'выведено из эксплуатации' THEN 1 ELSE 0 END), 0)
    FROM EQUIPMENTS
    WHERE workshop_id = :p_workshop_id
    INTO :total_equipment, :in_work_count, :in_repair_count, :in_idle_count, :decommissioned_count;

    SELECT
        COUNT(*),
        COALESCE(SUM(CASE WHEN wo.status IN ('выполнена', 'закрыта') THEN 1 ELSE 0 END), 0),
        COALESCE(SUM(CASE WHEN wo.planned_end < CURRENT_TIMESTAMP AND wo.status NOT IN ('выполнена', 'закрыта', 'отменена') THEN 1 ELSE 0 END), 0),
        COALESCE(SUM(wo.downtime_hours), 0)
    FROM WORK_ORDERS wo
    JOIN EQUIPMENTS eq ON wo.equipment_id = eq.id
    WHERE eq.workshop_id = :p_workshop_id
      AND wo.created_at BETWEEN :p_start_date AND :p_end_date
    INTO :created_orders, :completed_orders, :overdue_orders, :total_downtime_hours;

    SELECT LIST(mat_info, '; ')
    FROM (
        SELECT FIRST 5 m.material_name || ' (' || SUM(wom.quantity) || ' ' || m.unit || ')' AS mat_info
        FROM WORK_ORDER_MATERIALS wom
        JOIN WORK_ORDERS wo ON wom.work_order_id = wo.id
        JOIN EQUIPMENTS eq ON wo.equipment_id = eq.id
        JOIN MATERIALS m ON wom.material_id = m.id
        WHERE eq.workshop_id = :p_workshop_id
          AND wom.written_off_at BETWEEN :p_start_date AND :p_end_date
        GROUP BY m.material_name, m.unit
        ORDER BY SUM(wom.quantity) DESC
    )
    INTO :top_materials;

    SUSPEND;
END^

SET TERM ; ^

