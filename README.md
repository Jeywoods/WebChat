# WebChat

Чат в реальном времени на ASP.NET Core с SignalR и Identity.

## Возможности

- Регистрация и вход пользователей
- Три канала по умолчанию: FIIT, ServerProg, Graphics
- Обмен сообщениями в реальном времени
- Индикатор печати
- Счётчик пользователей онлайн
- Автоматическая генерация аватаров через DiceBear API
- История сообщений для каждого канала
- Создание новых каналов
- Адаптивный интерфейс на Tailwind CSS

## Технологии

- ASP.NET Core MVC
- SignalR (WebSocket)
- ASP.NET Core Identity
- Entity Framework Core
- SQLite
- Tailwind CSS

## Запуск

Требуется .NET 8 SDK.

```bash
git clone https://github.com/Jeywoods/WebChat.git
cd WebChat
dotnet run
