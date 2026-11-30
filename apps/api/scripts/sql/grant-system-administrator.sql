-- ============================================================================
-- Nōsu — Bootstrap idempotente do primeiro SystemAdministrator
-- ============================================================================
-- Uso (psql ou Neon SQL Editor):
--   1. Substitua 'admin@exemplo.com' pelo e-mail de um usuário já cadastrado,
--      ativo e não excluído em identity.users.
--   2. Execute o script completo (transacional e idempotente).
--   3. A permissão passa a valer na próxima requisição do usuário, sem novo login.
--
-- Com psql parametrizado:
--   psql "$DATABASE_URL" -v target_email='admin@exemplo.com' -f apps/api/scripts/sql/grant-system-administrator.sql
-- ============================================================================

DO $$
DECLARE
    v_target_email       text := 'admin@exemplo.com';
    v_normalized_email   text;
    v_user_id            uuid;
    v_role_id            uuid;
    v_inserted_role_id   uuid;
    v_now                timestamptz := clock_timestamp();
    v_epoch_ms           bigint;
    v_uuid_v7_role       uuid;
    v_uuid_v7_event      uuid;
BEGIN
    v_normalized_email := upper(trim(v_target_email));

    IF v_normalized_email IS NULL OR v_normalized_email = '' THEN
        RAISE EXCEPTION 'Target email must be provided.' USING ERRCODE = '22023';
    END IF;

    SELECT u.id
      INTO v_user_id
      FROM identity.users AS u
     WHERE u.normalized_email = v_normalized_email
       AND u.status = 'Active'
       AND u.deleted_at IS NULL;

    IF v_user_id IS NULL THEN
        RAISE EXCEPTION 'Active user with email "%" was not found in identity.users.', v_target_email
            USING ERRCODE = 'P0002';
    END IF;

    SELECT r.id
      INTO v_role_id
      FROM identity.roles AS r
     WHERE r.code = 'SystemAdministrator'
       AND r.scope = 'Platform';

    IF v_role_id IS NULL THEN
        RAISE EXCEPTION 'Platform role "SystemAdministrator" was not found in identity.roles.'
            USING ERRCODE = 'P0002';
    END IF;

    -- RFC 9562 UUID v7 compatible with PostgreSQL 16+ (no external extensions required).
    v_epoch_ms := floor(extract(epoch FROM v_now) * 1000)::bigint;
    v_uuid_v7_role := encode(
        set_byte(
            set_byte(
                overlay(
                    decode(replace(gen_random_uuid()::text, '-', ''), 'hex')
                    PLACING substring(int8send(v_epoch_ms) FROM 3 FOR 6)
                    FROM 1 FOR 6
                ),
                6,
                (get_byte(decode(replace(gen_random_uuid()::text, '-', ''), 'hex'), 6) & 15) | 112
            ),
            8,
            (get_byte(decode(replace(gen_random_uuid()::text, '-', ''), 'hex'), 8) & 63) | 128
        ),
        'hex'
    )::uuid;

    INSERT INTO identity.user_roles (id, user_id, role_id, created_at, created_by)
    VALUES (v_uuid_v7_role, v_user_id, v_role_id, v_now, NULL)
    ON CONFLICT (user_id, role_id) DO NOTHING
    RETURNING id INTO v_inserted_role_id;

    IF v_inserted_role_id IS NOT NULL THEN
        v_uuid_v7_event := encode(
            set_byte(
                set_byte(
                    overlay(
                        decode(replace(gen_random_uuid()::text, '-', ''), 'hex')
                        PLACING substring(int8send(v_epoch_ms) FROM 3 FOR 6)
                        FROM 1 FOR 6
                    ),
                    6,
                    (get_byte(decode(replace(gen_random_uuid()::text, '-', ''), 'hex'), 6) & 15) | 112
                ),
                8,
                (get_byte(decode(replace(gen_random_uuid()::text, '-', ''), 'hex'), 8) & 63) | 128
            ),
            'hex'
        )::uuid;

        INSERT INTO identity.security_events (
            id,
            event_type,
            user_id,
            session_id,
            ip_address,
            user_agent,
            correlation_id,
            metadata,
            occurred_at
        )
        VALUES (
            v_uuid_v7_event,
            'RoleAssigned',
            v_user_id,
            NULL,
            NULL,
            NULL,
            NULL,
            jsonb_build_object('roleCode', 'SystemAdministrator', 'source', 'sql-script'),
            v_now
        );

        RAISE NOTICE 'Role SystemAdministrator granted to user % (%).', v_user_id, v_target_email;
    ELSE
        RAISE NOTICE 'User % (%) already has role SystemAdministrator. No changes applied.', v_user_id, v_target_email;
    END IF;
END
$$;
