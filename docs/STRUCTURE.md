# Структура проекта

Все пути ниже указаны относительно корня решения `ServerFileProgram/`.

## Корень решения

- `.vscode/extensions.json` — рекомендуемые расширения VS Code, включая
  инструменты C#.
- `.vscode/launch.json` — конфигурация запуска и отладки сервера и клиента.
- `.vscode/tasks.json` — команды сборки и запуска из панели задач VS Code.
- `.editorconfig` — правила отступов, окончаний строк и форматирования.
- `.gitignore` — исключает `bin/`, `obj/`, локальные настройки, секреты,
  временные файлы и результаты сборки.
- `Directory.Build.props` — общие для всех проектов настройки .NET:
  nullable reference types, implicit usings, уровень анализа и версия языка.
- `global.json` — фиксирует используемую версию .NET SDK.
- `ServerFileProgram.slnx` — XML-решение, включающее все четыре проекта.
- `docker-compose.yml` — конфигурация локального PostgreSQL для сервера.
  Пароль задаётся через `${POSTGRES_PASSWORD:-local_dev_password}`.
- `README.md` — требования, настройка окружения, запуск приложения и тестов.
- `docs/API.md` — описание REST API, маршрутов и форматов запросов/ответов.
- `docs/SOURCES.md` — источники, использованные при реализации алгоритмов.
- `docs/STRUCTURE.md` — этот файл, описание назначения каждого файла проекта.
- `docs/MAGENTA.pdf` — спецификация MAGENTA.
- `docs/RC6.pdf` — спецификация RC6.
- `docs/er.png` — ER-диаграмма базы данных.
- `docs/structure.png` — схема структуры проекта.

Файла `.env.example` нет: Compose использует значение пароля по умолчанию,
которое можно переопределить переменной окружения `POSTGRES_PASSWORD`.
Файла `ServerFileProgram.sln` нет: используется `ServerFileProgram.slnx`.

## ServerFileProgram.Client

Настольное приложение Avalonia. Шифрование и расшифрование выполняются на
клиенте; ключи остаются на компьютере пользователя.

### Api

- `Api/ApiClient.cs` — HTTP-клиент REST API: предварительная проверка
  доступности логина, регистрация, вход и операции с файлами и ключами.

### Keys

- `Keys/KeysStorage.cs` — проверка пустоты папки, создание, чтение и
  копирование локальных файлов ключей MAGENTA и RC6. Путь по умолчанию —
  `%LOCALAPPDATA%/ServerFileProgram/Keys`.

### Ciphers

- `Ciphers/CipherMagenta.cs` — реализация блочного шифра MAGENTA.
- `Ciphers/CipherRc6.cs` — реализация блочного шифра RC6.

### Modes

- `Modes/ModeEcb.cs` — режим ECB.
- `Modes/ModeCbc.cs` — режим CBC.
- `Modes/ModePcbc.cs` — режим PCBC.
- `Modes/ModeCfb.cs` — режим CFB.
- `Modes/ModeOfb.cs` — режим OFB.
- `Modes/ModeCtr.cs` — режим CTR.
- `Modes/ModeRandomDelta.cs` — режим Random Delta.

### Paddings

- `Paddings/PaddingZeros.cs` — нулевая набивка с восстановлением по
  исходному размеру.
- `Paddings/PaddingAnsiX923.cs` — набивка ANSI X.923.
- `Paddings/PaddingPkcs7.cs` — набивка PKCS7.
- `Paddings/PaddingIso10126.cs` — набивка ISO 10126.

### Cryptography

- `Cryptography/IBlockCipher.cs` — общий интерфейс блочного шифра.
- `Cryptography/CipherResolver.cs` — создание реализации шифра по типу
  алгоритма и параметрам раундов.
- `Cryptography/FileCipherParameters.cs` — параметры шифрования файла.
- `Cryptography/EncryptionResult.cs` — результат шифрования: шифротекст и IV.
- `Cryptography/FileCipherProcessor.cs` — полный процесс шифрования и
  расшифрования файлов.
- `Cryptography/CipherModesProcessor.cs` — выбор режима, создание IV и
  маршрутизация операций шифрования/расшифрования.
- `Cryptography/CipherModesPrimitives.cs` — общие проверки и примитивы,
  используемые режимами.
- `Cryptography/CounterModesProcessor.cs` — общая обработка счётчиков для
  CTR и Random Delta.
- `Cryptography/PaddingsProcessor.cs` — выбор схемы набивки и снятие набивки.
- `Cryptography/PaddingsPrimitives.cs` — общие проверки и операции для
  набивок.

### Settings

- `Settings/ClientSettings.cs` — локальные настройки клиента. Путь скачивания
  хранится в `%LOCALAPPDATA%/ServerFileProgram/Settings/settings.json`;
  начальное значение — `%LOCALAPPDATA%/ServerFileProgram/Files`.

### ViewModels

- `ViewModels/ViewModelBase.cs` — базовый класс уведомлений об изменении
  свойств для привязок Avalonia.
- `ViewModels/LoginViewModel.cs` — состояние и логика формы входа.
- `ViewModels/RegisterViewModel.cs` — состояние и логика регистрации:
  сначала проверяет логин через REST API, затем проверяет папку и создаёт
  локальные ключи.
- `ViewModels/FilesViewModel.cs` — список файлов, выбор, обновление,
  удаление и смена папки ключей.

### Views

- `Views/MainWindow.axaml` — XAML главного окна и контейнера страниц.
- `Views/MainWindow.axaml.cs` — переключение экранов, жизненный цикл API
  клиента и обработка входа/выхода.
- `Views/LoginView.axaml` — разметка формы входа.
- `Views/LoginView.axaml.cs` — обработчики формы входа.
- `Views/RegisterView.axaml` — разметка формы регистрации.
- `Views/RegisterView.axaml.cs` — обработчики регистрации и выбора папки
  ключей.
- `Views/FilesView.axaml` — список файлов, приветствие, пути к папкам и
  кнопки операций.
- `Views/FilesView.axaml.cs` — загрузка списка, скачивание с расшифрованием,
  удаление, смена папок и отображение ошибок.
- `Views/UploadWindow.axaml` — интерфейс настроек загрузки и криптографии.
- `Views/UploadWindow.axaml.cs` — чтение файла, шифрование на клиенте и
  отправка шифротекста через REST API.
- `Views/MessageBoxWindow.axaml` — разметка диалогового окна сообщений.
- `Views/MessageBoxWindow.axaml.cs` — показ сообщений и запросов подтверждения.

### Файлы проекта Client

- `App.axaml` — ресурсы и стили Avalonia.
- `App.axaml.cs` — инициализация Avalonia и создание главного окна.
- `Program.cs` — точка входа настольного приложения.
- `ServerFileProgram.Client.csproj` — целевая платформа, Avalonia-пакеты,
  подавление предупреждения AVLN3001 и ссылка на Shared.

## ServerFileProgram.Server

ASP.NET Core Minimal API. Сервер хранит зашифрованные файлы и метаданные,
проверяет авторизацию и владение файлами. Прямое подключение пользователя к
PostgreSQL не предусмотрено.

### Authentication

- `Authentication/CurrentUser.cs` — получение идентификатора пользователя
  из claims авторизованного запроса.
- `Authentication/JwtIssuer.cs` — выпуск JWT и формирование ответа входа.
- `Authentication/PasswordHasher.cs` — хеширование и проверка паролей.

### Database

- `Database/DatabaseInitializer.cs` — применение SQL-схемы при запуске
  сервера.
- `Database/Schema.sql` — таблицы пользователей, файлов и справочников
  алгоритмов, режимов и набивок, ограничения и индексы.

### Endpoints

- `Endpoints/AuthEndpoints.cs` — REST-маршруты проверки доступности логина,
  регистрации и входа.
- `Endpoints/FilesEndpoints.cs` — REST-маршруты списка, загрузки, скачивания
  и удаления файлов; проверка метаданных и прав владельца.
- `Endpoints/UserEndpoints.cs` — REST-маршрут изменения пути к папке ключей.

### Records

- `Records/FileRecord.cs` — запись метаданных файла, используемая сервером.
- `Records/UserRecord.cs` — запись пользователя из базы данных.

### Repositories

- `Repositories/FileRepository.cs` — параметризованные SQL-операции с
  метаданными файлов.
- `Repositories/UserRepository.cs` — параметризованные SQL-операции
  пользователей и их учётных данных.

### Storage

- `Storage/FilesStorage.cs` — сохранение, чтение и удаление шифротекста
  в файловой системе сервера.

### Остальные файлы Server

- `Properties/launchSettings.json` — профиль локального запуска сервера на
  `http://localhost:5000` в окружении Development.
- `Program.cs` — конфигурация ASP.NET Core, DI, JWT, обработка ошибок,
  подключение PostgreSQL и регистрация REST-маршрутов.
- `appsettings.json` — настройки по умолчанию для строки подключения,
  JWT и каталога серверного файлового хранилища.
- `ServerFileProgram.Server.csproj` — Web SDK, NuGet-зависимости,
  встроенный SQL-ресурс и ссылка на Shared.

Файла `appsettings.Development.example.json` нет. Локальные секреты задаются
переменными окружения или локальной конфигурацией, не добавляемой в Git.

## ServerFileProgram.Shared

Общие контракты REST API и типы, используемые клиентом и сервером.

### Authentication

- `Authentication/LoginRequest.cs` — запрос входа.
- `Authentication/LoginResponse.cs` — ответ входа, включая токен, путь к
  ключам и логин пользователя.
- `Authentication/RegisterRequest.cs` — запрос регистрации.
- `Authentication/RegisterResponse.cs` — ответ успешной регистрации.

### FileOperations

- `FileOperations/UploadRequest.cs` — шифротекст и метаданные загружаемого
  файла.
- `FileOperations/UploadResponse.cs` — идентификатор загруженного файла.
- `FileOperations/FileInfoResponse.cs` — метаданные файла в списке и ответе
  скачивания.
- `FileOperations/DownloadResponse.cs` — метаданные и шифротекст скачиваемого
  файла.

### UserOperations

- `UserOperations/UpdateKeyFolderRequest.cs` — новый путь к локальной папке
  ключей, зарегистрированный на сервере.

### Types

- `Types/AlgorithmType.cs` — перечисление алгоритмов MAGENTA и RC6.
- `Types/ModeType.cs` — перечисление режимов шифрования.
- `Types/PaddingType.cs` — перечисление схем набивки.
- `Types/CipherMapper.cs` — преобразование типов криптографии в коды,
  хранящиеся в PostgreSQL и передаваемые по API.

### Остальные файлы Shared

- `ErrorResponse.cs` — единый формат сообщения об ошибке API.
- `ServerFileProgram.Shared.csproj` — библиотека общих типов .NET 10.

## ServerFileProgram.Tests

### Client

- `Client/ClientSettingsTests.cs` — проверка пути по умолчанию и сохранения/
  загрузки локальных настроек клиента во временном файле.

### Cryptography

- `Cryptography/CipherEncryptionTests.cs` — тесты round-trip для алгоритмов,
  режимов и набивок.
- `Cryptography/KeysStorageTests.cs` — тесты шести ключевых файлов,
  чтения и копирования ключей, а также запрета непустых папок.
- `Cryptography/MagentaTests.cs` — контрольные тесты MAGENTA.
- `Cryptography/PaddingsTests.cs` — тесты всех схем набивки.
- `Cryptography/Rc6Tests.cs` — контрольные тесты RC6.

### Integration

- `Integration/ApiTests.cs` — интеграционный сценарий REST API: регистрация,
  вход, загрузка, список, скачивание, проверка владения и удаление.
- `Integration/TestPostgreSqlContainer.cs` — только жизненный цикл временного
  PostgreSQL 16 Testcontainers-контейнера с уникальным именем.
- `Integration/TestServerHost.cs` — отдельный наследник
  `WebApplicationFactory<Program>`, который передаёт тестовую строку
  подключения и настройки тестового сервера через конфигурацию хоста.

### Остальные файлы Tests

- `GlobalUsings.cs` — общие using-директивы тестового проекта.
- `ServerFileProgram.Tests.csproj` — xUnit, Test SDK, Testcontainers,
  ASP.NET Core TestHost, криптографический пакет и ссылки на проекты решения.
