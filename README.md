# ServerFileProgram

Курсовой проект посвящён реализации симметричных алгоритмов шифрования и серверного приложения, шифрующего файлы на стороне клиента. \
Выполнен вариант 24: MAGENTA и RC6. \
Выполнил: Воровицкая Анастасия Романовна М8О-313БВ-24. \
Реализовано: Клиент-серверное приложение для хранения зашифрованных файлов. Шифрование и расшифрование выполняются на клиенте. Ключи шифрования хранятся на клиентском компьютере и не отправляются на сервер. Сервер хранит зашифрованное содержимое и метаданные, проверяет владение файлами и защищает REST API JWT-аутентификацией. Пользователь взаимодействует с сервером через REST API и не подключается к PostgreSQL напрямую.


## Требования

- Windows 11;
- .NET 10 SDK;
- VS Code и расширение C# Dev Kit;
- Docker Desktop с запущенным Docker Engine;
- Git Bash (MINGW64) для приведённых ниже команд.

## Структура решения

Решение состоит из четырёх проектов:

- `ServerFileProgram.Client` — настольный клиент Avalonia;
- `ServerFileProgram.Server` — ASP.NET Core Minimal API;
- `ServerFileProgram.Shared` — DTO, перечисления и общие типы;
- `ServerFileProgram.Tests` — модульные и интеграционные тесты.

Описания файлов решения:
- [`docs/STRUCTURE.md`](docs/STRUCTURE.md) - структура проекта;
- [`docs/API.md`](docs/API.md) - контракты REST API;
- [`docs/SOURCES.md`](docs/SOURCES.md) - использованные источники;
- [`docs/er.png`](docs/er.png) — ER-диаграмма базы данных;
- [`docs/structure.png`](docs/structure.png) — схема структуры проекта.

## Настройка окружения

Откройте Git Bash в корне `ServerFileProgram` — в папке с `ServerFileProgram.slnx`. \
Восстановите пакеты решения:

```bash
dotnet restore ServerFileProgram.slnx
```

Для PostgreSQL используется Docker Compose. Необходимо запустить Docker Engine. \
Если не нужен собственный пароль:

```bash
docker compose up -d
```

Если нужен собственный пароль, задайте его в окружении Git Bash до запуска Docker Compose и сервера:

```bash
export POSTGRES_PASSWORD='your_local_password'
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=server_file_program;Username=server_file_user;Password=${POSTGRES_PASSWORD}"
docker compose up -d
```

Для локальной разработки с настройками по умолчанию сервер использует
`server_file_user` и `local_dev_password`. \
Не используйте этот пароль в производственной среде.

Задайте секрет подписи JWT (не менее 32 случайных байт):

```bash
export Jwt__SigningKey="$(openssl rand -base64 48)"
```

`Jwt__SigningKey` и `ConnectionStrings__DefaultConnection` — переменные
конфигурации .NET. Их значения переопределяют соответствующие значения
`appsettings.json`. Не записывайте реальные секреты в Git.

## Запуск приложения

Сначала запустите сервер в первом терминале Git Bash:

```bash
dotnet run --project ServerFileProgram.Server/ServerFileProgram.Server.csproj
```

Сервер запускается по адресу `http://localhost:5000`. 

В другом терминале запустите клиент:

```bash
dotnet run --project ServerFileProgram.Client/ServerFileProgram.Client.csproj
```

Клиент по умолчанию обращается к `http://localhost:5000/`. \
При необходимости адрес можно переопределить переменной `SERVER_FILE_API_URL`.

```bash
export SERVER_FILE_API_URL='http://localhost:5000/'
```

Перед генерацией ключей клиент проверяет логин через REST API. 
Если логин уже занят, регистрация прекращается без создания ключей. 
Для новых ключей можно выбрать только отсутствующую или существующую пустую папку.

При регистрации клиент создаёт набор ключей в `%LOCALAPPDATA%/ServerFileProgram/Keys`. 
Папку можно изменить в приложении.
Настройки папки скачивания сохраняются отдельно в `%LOCALAPPDATA%/ServerFileProgram/Settings/settings.json`.
Папка по умолчанию — `%LOCALAPPDATA%/ServerFileProgram/Files`. 
После выбора места сохранения конкретного файла настройка по умолчанию не меняется.

## Запуск тестов

Интеграционные тесты используют Testcontainers и отдельный временный PostgreSQL-контейнер `postgres:16-alpine`. Они не используют локальную БД и не требуют предварительной настройки `TEST_DATABASE_CONNECTION` или других переменных подключения. Строка подключения к тестовой БД получается автоматически от Testcontainers. Docker Desktop должен быть запущен.

Если Testcontainers не может самостоятельно скачать образ, выполните один раз
вручную:

```bash
docker pull postgres:16-alpine
```

Затем запустите все тесты одной командой из корня решения:

```bash
dotnet test ServerFileProgram.slnx
```

Сборка без запуска тестов:

```bash
dotnet build ServerFileProgram.slnx
```

Тестовый контейнер получает уникальное имя вида `testserverfileprogram-<уникальный-суффикс>` и удаляется после завершения фикстуры. `TestPostgreSqlContainer` управляет только PostgreSQL. `TestServerHost` отдельно настраивает `WebApplicationFactory<Program>`.

## Остановка PostgreSQL

```bash
docker compose down
```

Чтобы удалить локальные данные БД (операция необратима):

```bash
docker compose down -v
```
