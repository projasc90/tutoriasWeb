-- ============================================================================
-- Verificación de datos — OOM en generación de slots (ERR-BE-014)
--
-- SOLO LECTURA. No modifica nada. Pensado para ejecutarse contra la BD real
-- (Neon o la local de docker-compose) después del despliegue del arreglo.
--
--   psql "$DATABASE_URL" -f api/scripts/verify-slot-oom.sql
--   psql "$DATABASE_URL_UNPOOLED" -f api/scripts/verify-slot-oom.sql
--
-- Lee primero el resultado de las consultas 1 y 2:
--   * 1 → tutores con franjas que terminan a las 23:00 (los que disparaban el OOM).
--   * 2 → volumen de slots por tutor en el horizonte (detecta residuos masivos).
-- ============================================================================

-- ── 1. Franjas que terminaban a las 23:00 (disparadoras del bucle infinito) ──
SELECT
    t.id                                   AS tutor_id,
    t.name                                 AS tutor,
    t.timezone_id,
    a.weekday,                              -- 0 = domingo … 6 = sábado
    a.start_local,
    a.end_local,
    a.weekly_enabled,
    a.is_recurring,
    a.anchor_date
FROM tutor_availability AS a
JOIN tutors AS t ON t.id = a.tutor_id
WHERE a.end_local = TIME '23:00'
ORDER BY t.name, a.weekday, a.start_local;

-- ── 2. Slots ya persistidos por tutor (horizonte total; sin generar nada) ────
-- Si tras desplegar el arreglo aparecen decenas de miles de filas para un solo
-- tutor, son residuos de una ejecución anterior que murió a mitad del bucle.
SELECT
    s.tutor_id,
    t.name                                            AS tutor,
    count(*)                                          AS slots_total,
    count(*) FILTER (WHERE s.start_at < now())        AS slots_pasados,
    count(*) FILTER (WHERE s.start_at >= now())       AS slots_futuros,
    min(s.start_at)                                   AS primer_slot,
    max(s.start_at)                                   AS ultimo_slot
FROM slots AS s
JOIN tutors AS t ON t.id = s.tutor_id
GROUP BY s.tutor_id, t.name
ORDER BY slots_total DESC;

-- ── 3. Slots con duración inválida (end <= start) ────────────────────────────
-- El bug, antes de desbordar, insertaba el cupo de 23:00 con fin 00:00 del mismo
-- día. Debe devolver 0 filas.
SELECT s.id, s.tutor_id, s.start_at, s.end_at
FROM slots AS s
WHERE s.end_at <= s.start_at
ORDER BY s.start_at;

-- ── 4. Slots futuros que no son de 1 hora exacta ─────────────────────────────
-- Detecta huecos raros de DST o duraciones inesperadas. Debe devolver 0 filas.
SELECT s.id, s.tutor_id, s.start_at, s.end_at,
       (s.end_at - s.start_at) AS duracion
FROM slots AS s
WHERE s.start_at >= now()
  AND (s.end_at - s.start_at) <> INTERVAL '1 hour'
ORDER BY s.start_at
LIMIT 50;

-- ── 5. Ventana máxima configurada por el Admin (debe estar en 1..56) ────────
SELECT id, booking_horizon_days, slot_duration_minutes, updated_at
FROM booking_rules
LIMIT 1;

-- ── 6. Slots con reserva activa que quedaron fuera del horario del tutor ────
-- Se conservan a propósito (la sesión ya está comprometida con el estudiante):
-- esta consulta es informativa, no un error.
SELECT DISTINCT s.tutor_id, t.name AS tutor, count(*) AS slots_fuera_de_horario
FROM reservations AS r
JOIN slots AS s ON s.id = r.slot_id
JOIN tutors AS t ON t.id = s.tutor_id
WHERE r.status IN (1, 2)   -- PendingPayment / Confirmed
GROUP BY s.tutor_id, t.name;
