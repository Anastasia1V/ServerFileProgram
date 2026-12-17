-- PostgreSQL schema for ServerFileProgram.
-- The relations are in 3NF:
-- 1) every table has a primary key;
-- 2) non-key columns describe only the row identified by that key;
-- 3) algorithm, mode and padding names are stored in lookup tables once.
-- stored_files contains references to those lookup tables, not repeated names.
-- app_users contains account attributes; stored_files contains file attributes.

CREATE TABLE IF NOT EXISTS app_users
(
    user_id UUID PRIMARY KEY,
    login VARCHAR(64) NOT NULL UNIQUE,
    password_hash BYTEA NOT NULL,
    password_salt BYTEA NOT NULL,
    user_keys_path TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT app_users_login_not_empty CHECK (length(login) > 0),
    CONSTRAINT app_users_hash_length CHECK (octet_length(password_hash) = 32),
    CONSTRAINT app_users_salt_length CHECK (octet_length(password_salt) = 16)
);

CREATE TABLE IF NOT EXISTS cipher_algorithms
(
    algorithm_id SMALLINT PRIMARY KEY,
    code VARCHAR(16) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS cipher_modes
(
    cipher_mode_id SMALLINT PRIMARY KEY,
    code VARCHAR(24) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS padding_modes
(
    padding_mode_id SMALLINT PRIMARY KEY,
    code VARCHAR(24) NOT NULL UNIQUE
);

INSERT INTO cipher_algorithms (algorithm_id, code)
VALUES (1, 'MAGENTA'), (2, 'RC6')
ON CONFLICT (algorithm_id) DO NOTHING;

INSERT INTO cipher_modes (cipher_mode_id, code)
VALUES
    (1, 'ECB'),
    (2, 'CBC'),
    (3, 'PCBC'),
    (4, 'CFB'),
    (5, 'OFB'),
    (6, 'CTR'),
    (7, 'RANDOM_DELTA')
ON CONFLICT (cipher_mode_id) DO NOTHING;

INSERT INTO padding_modes (padding_mode_id, code)
VALUES
    (1, 'ZEROS'),
    (2, 'ANSI_X923'),
    (3, 'PKCS7'),
    (4, 'ISO10126')
ON CONFLICT (padding_mode_id) DO NOTHING;

CREATE TABLE IF NOT EXISTS stored_files
(
    file_id UUID PRIMARY KEY,
    owner_id UUID NOT NULL REFERENCES app_users(user_id)
        ON DELETE CASCADE,
    storage_path TEXT NOT NULL UNIQUE,
    original_name VARCHAR(255) NOT NULL,
    original_size_bytes BIGINT NOT NULL,
    ciphertext_size_bytes BIGINT NOT NULL,
    algorithm_id SMALLINT NOT NULL REFERENCES cipher_algorithms(algorithm_id),
    key_size_bytes SMALLINT NOT NULL,
    rounds SMALLINT NOT NULL,
    cipher_mode_id SMALLINT NOT NULL REFERENCES cipher_modes(cipher_mode_id),
    padding_mode_id SMALLINT NOT NULL REFERENCES padding_modes(padding_mode_id),
    iv BYTEA NULL,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT stored_files_original_size CHECK (original_size_bytes >= 0),
    CONSTRAINT stored_files_ciphertext_size CHECK (
        ciphertext_size_bytes >= 0 AND ciphertext_size_bytes % 16 = 0
    ),
    CONSTRAINT stored_files_key_size CHECK (
        key_size_bytes IN (16, 24, 32)
    ),
    CONSTRAINT stored_files_rounds CHECK (rounds BETWEEN 1 AND 255),
    CONSTRAINT stored_files_algorithm_rounds CHECK (
        (algorithm_id = 1 AND (
            (key_size_bytes IN (16, 24) AND rounds = 6)
            OR (key_size_bytes = 32 AND rounds = 8)
        ))
        OR algorithm_id = 2
    ),
    CONSTRAINT stored_files_iv_size CHECK (
        (cipher_mode_id = 1 AND iv IS NULL)
        OR (cipher_mode_id BETWEEN 2 AND 6
            AND iv IS NOT NULL AND octet_length(iv) = 16)
        OR (cipher_mode_id = 7
            AND iv IS NOT NULL
            AND octet_length(iv) = 24
            AND CASE
                WHEN octet_length(iv) = 24
                THEN (get_byte(iv, 23) & 1) = 1
                ELSE FALSE
            END)
    )
);

CREATE INDEX IF NOT EXISTS stored_files_owner_created_index
    ON stored_files (owner_id, created_at DESC);

COMMENT ON TABLE stored_files IS
    'Метаданные файлов; содержимое хранится в файловой системе '
    'в виде шифротекста.';

COMMENT ON COLUMN stored_files.rounds IS
    'Для MAGENTA число раундов производно от длины ключа (6 для 16/24 байт, '
    '8 для 32 байт); поле сохранено для выдачи метаданных. Для RC6 '
    'число раундов выбирает пользователь. Это осознанное хранение '
    'производного атрибута для MAGENTA.';

COMMENT ON COLUMN stored_files.iv IS
    'IV для режимов CBC/PCBC/CFB/OFB/CTR/Random Delta. '
    'Для Random Delta значение дельты (или его расположение внутри IV) — '
    'по реализации из OK1. Для ECB — NULL';

COMMENT ON COLUMN stored_files.original_size_bytes IS
    'Исходный размер файла до набивки и шифрования; нужен для Zeros.';

COMMENT ON COLUMN stored_files.ciphertext_size_bytes IS
    'Фактический размер сохранённого шифротекста после набивки.';
