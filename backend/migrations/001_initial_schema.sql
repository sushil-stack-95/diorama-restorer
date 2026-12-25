-- Diorama Restorer — MySQL 8+ Relational Schema (SDD v1.1 + QA Fixes)
-- Preserves financial/IAP audit records on account deletion via anonymization (deleted_at)
-- rather than cascading hard-deletes across coin_ledger / iap_receipts.

CREATE TABLE IF NOT EXISTS players (
    user_id            VARCHAR(64)  PRIMARY KEY,
    device_uuid_hash   CHAR(64)     NULL UNIQUE,
    play_games_id      VARCHAR(128) NULL UNIQUE,
    created_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    last_seen_at       TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    deleted_at         TIMESTAMP(3) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS save_snapshots (
    user_id            VARCHAR(64)  PRIMARY KEY,
    schema_version     SMALLINT     NOT NULL DEFAULT 3,
    revision           INT UNSIGNED NOT NULL DEFAULT 0,
    snapshot_json      JSON         NOT NULL,
    updated_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    CONSTRAINT fk_save_player FOREIGN KEY (user_id) REFERENCES players(user_id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Append-only ledger preventing client save-editing of soft currency.
-- Retained with anonymized player record on account deletion for accounting/chargeback audit.
CREATE TABLE IF NOT EXISTS coin_ledger (
    id                 BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    user_id            VARCHAR(64)  NOT NULL,
    idempotency_key    VARCHAR(128) NOT NULL UNIQUE,
    delta_coins        INT          NOT NULL,
    reason             VARCHAR(64)  NOT NULL, -- diorama_complete | rewarded_2x | shelf_unlock | iap_pack | iap_refund
    ref_id             VARCHAR(128) NULL,
    created_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    INDEX idx_ledger_user_time (user_id, created_at),
    CONSTRAINT fk_ledger_player FOREIGN KEY (user_id) REFERENCES players(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS iap_receipts (
    purchase_token     VARCHAR(255) PRIMARY KEY,
    user_id            VARCHAR(64)  NOT NULL,
    product_id         VARCHAR(96)  NOT NULL,
    order_id           VARCHAR(128) NULL,
    platform           ENUM('google_play', 'app_store') NOT NULL DEFAULT 'google_play',
    status             ENUM('verified', 'refunded', 'revoked', 'pending') NOT NULL DEFAULT 'verified',
    raw_payload_json   JSON         NULL,
    verified_at        TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    updated_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    INDEX idx_iap_user_status (user_id, status),
    CONSTRAINT fk_iap_player FOREIGN KEY (user_id) REFERENCES players(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Reference-counted entitlement grants keyed by source purchase_token so revoking one pack
-- never strips a shared entitlement (e.g., no_ads) still held from another active purchase.
CREATE TABLE IF NOT EXISTS player_entitlement_grants (
    user_id            VARCHAR(64)  NOT NULL,
    entitlement_key    VARCHAR(96)  NOT NULL,
    source_token       VARCHAR(255) NOT NULL,
    granted_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    revoked_at         TIMESTAMP(3) NULL,
    PRIMARY KEY (user_id, entitlement_key, source_token),
    CONSTRAINT fk_ent_player FOREIGN KEY (user_id) REFERENCES players(user_id) ON DELETE CASCADE,
    CONSTRAINT fk_ent_receipt FOREIGN KEY (source_token) REFERENCES iap_receipts(purchase_token) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS diorama_catalog (
    diorama_id         VARCHAR(64)  PRIMARY KEY,
    shelf_id           VARCHAR(64)  NOT NULL,
    bundle_key         VARCHAR(128) NOT NULL,
    manifest_version   INT UNSIGNED NOT NULL,
    bundled_base_app   BOOLEAN      NOT NULL DEFAULT FALSE,
    manifest_json      JSON         NOT NULL,
    active             BOOLEAN      NOT NULL DEFAULT TRUE,
    updated_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    INDEX idx_catalog_shelf (shelf_id, active)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS remote_configs (
    config_key         VARCHAR(64)  PRIMARY KEY,
    version            INT UNSIGNED NOT NULL DEFAULT 1,
    payload_json       JSON         NOT NULL,
    updated_at         TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS telemetry_events (
    id                 BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    user_id            VARCHAR(64)  NULL,
    event_name         VARCHAR(64)  NOT NULL,
    payload_json       JSON         NOT NULL,
    client_ts          TIMESTAMP(3) NOT NULL,
    ingested_at        TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    INDEX idx_telemetry_event_time (event_name, client_ts)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
