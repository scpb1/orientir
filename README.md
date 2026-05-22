# Ориентир (клиентская версия)

Автономное WPF-приложение для психологического тестирования в школе. Вся бизнес-логика и база данных работают **на компьютере пользователя** — отдельный backend API и PostgreSQL не нужны.

## Отличия от серверной версии (`orientir/`)

| Аспект | Серверная версия | `orientir_client` |
|--------|------------------|-------------------|
| Архитектура | WPF + REST API + PostgreSQL | Только WPF + встроенная логика |
| База данных | PostgreSQL 16 | SQLite (файл в `%LocalAppData%\Orientir\orientir.db`) |
| Настройка API в UI | Экран входа и «Настройки» | Нет |
| Первый запуск | Bootstrap через HTTP + токен | Автосоздание демо-психолога в локальной БД |

Функциональность (учащиеся, тесты, импорт Excel, прохождение, результаты, кабинет психолога) сохранена.

## Вход психолога (как в демо серверной версии)

- **Логин:** `psychologist`
- **Пароль:** `Test1234`

Учётная запись создаётся автоматически при первом запуске, если в базе ещё нет психолога. Если вы уже проходили «первичную установку» с другим логином — удалите `%LocalAppData%\Orientir\orientir.db` и запустите приложение снова.

## Требования

- Windows 10/11
- [.NET SDK 9.0](https://dotnet.microsoft.com/download)

## Запуск

```powershell
cd orientir_client
dotnet run --project src/Orientir.Desktop/Orientir.Desktop.csproj
```

При первом запуске создаётся локальная БД и, если психолога ещё нет, открывается мастер создания первой учётной записи.

## Сборка

```powershell
dotnet build orientir_client/Orientir.sln
```

## Миграции БД (разработка)

```powershell
dotnet ef migrations add <Name> `
  --project src/Orientir.Infrastructure/Orientir.Infrastructure.csproj
```

## Структура решения

- `Orientir.Domain` — сущности
- `Orientir.Application` — MediatR, команды и запросы
- `Orientir.Infrastructure` — EF Core (SQLite), репозитории, импорт Excel
- `Orientir.Desktop` — WPF UI, `LocalApiClient` (локальная замена HTTP API)

Демо-файлы Excel для импорта: `../orientir/docs/examples/`.
