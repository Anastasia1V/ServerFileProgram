# REST API

Все ответы и запросы используют JSON (`System.Text.Json`). Массивы `byte[]`
передаются в JSON в Base64. Для маршрутов файлов и пользовательских настроек
необходим заголовок `Authorization: Bearer <JWT>`. Маршруты `/health`,
`/auth/check-login`, `/auth/register` и `/auth/login` доступны без токена.

## Проверка доступности логина

`GET /auth/check-login?login=<login>` выполняет предварительную проверку
логина перед созданием локальных ключей. Ответы:

- `204 No Content` — логин свободен;
- `400 Bad Request` — логин не соответствует требованиям;
- `409 Conflict` — пользователь с таким логином уже существует.

Это предварительная проверка для интерфейса. `POST /auth/register`
самостоятельно повторно проверяет уникальность логина в PostgreSQL.

## Регистрация

`POST /auth/register`

```json
{
  "login": "student",
  "password": "strong-password",
  "userKeysPath": "/home/student/.local/share/ServerFileProgram/Keys"
}
```

Успех: `201 Created`, объект с `userId`, `login`, `createdAt`.
Повторный логин: `409 Conflict`. Перед отправкой этого запроса клиент
проверяет доступность логина и создаёт шесть ключевых файлов только в новой
или существующей пустой папке. Сервер хранит только путь к папке ключей.

## Авторизация

`POST /auth/login`

```json
{
  "login": "student",
  "password": "strong-password"
}
```

Успех: `200 OK`, объект с `accessToken`, `tokenType`, `expiresAt`, `userKeysPath` и `login`. Неверные учётные данные: `401 Unauthorized`.

## Список файлов

`GET /files`

Успех: `200 OK`, массив объектов с `fileId`, `originalName`, `filePath`,
`originalSizeBytes`, `ciphertextSizeBytes`, `algorithm`, `keySizeBytes`,
`rounds`, `cipherMode`, `paddingMode`, `iv`, `createdAt`.
`originalSizeBytes` — размер исходного файла до набивки.

## Загрузка

`POST /files`

```json
{
  "originalName": "document.bin",
  "originalSizeBytes": 123,
  "ciphertextSizeBytes": 128,
  "algorithm": "RC6",
  "keySizeBytes": 16,
  "rounds": 20,
  "cipherMode": "CBC",
  "paddingMode": "ZEROS",
  "iv": "AAECAwQFBgcICQoLDA0ODw==",
  "ciphertext": "..."
}
```

Для ECB `iv` равен `null`; для обычных режимов он содержит 16 байт; для
Random Delta он содержит 24 байта (счётчик 16 байт и нечётная дельта 8 байт).
Успех: `201 Created` и `fileId`. Сервер проверяет согласованность параметров,
размеров и IV, но не расшифровывает содержимое.

## Скачивание

`GET /files/{id}`

Успех: `200 OK`, объект `{ "metadata": { ... }, "ciphertext": "..." }`.
В `metadata` входят исходный размер и все параметры, необходимые клиенту для
дешифрования. Чужой или отсутствующий идентификатор возвращает `404 Not Found`.

## Удаление и папка ключей

`DELETE /files/{id}` — `204 No Content` после удаления принадлежащего
пользователю файла и записи метаданных.

`PUT /users/me/key-folder`

```json
{
  "userKeysPath": "/home/student/Keys"
}
```

Успех: `204 No Content`. Сервер сохраняет только строку пути и не пытается
обращаться к файловой системе клиента.

## Проверка состояния

`GET /health` — `200 OK`, `{"status":"ok"}`.
