# Развёртывание БД и приложения «Белла Виста» на другом компьютере

## Файл дампа
`bellavista_db.sql` — полный самодостаточный дамп (`pg_dump --create --clean`):
создаёт базу, типы, таблицы, индексы, представления, функции и все данные.
Снят с PostgreSQL 18.

## 1. Установить PostgreSQL
PostgreSQL **17 или 18**. На версии ниже 17 разворачивайте не дампом, а скриптами
из каталога `db/` (`01_schema.sql` → `02_views_functions.sql` → `03_seed.sql`).

## 2. Восстановить базу из дампа
Подключаемся к служебной базе `postgres` — дамп сам пересоздаёт `bellavista_db`:

```powershell
$env:PGPASSWORD="ВАШ_ПАРОЛЬ"
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -p ПОРТ -d postgres -f bellavista_db.sql
```
`ПОРТ` — порт PostgreSQL на новом ПК (обычно стандартный **5432**).

## 3. Указать приложению строку подключения
Приложение читает строку из переменной окружения `RESTAURANT_DB`, а если её нет —
из кода (`src/Restaurant.Data/Db.cs`, поле `DefaultConnectionString`).

**Способ А (рекомендуется):**
```powershell
setx RESTAURANT_DB "Host=localhost;Port=5432;Database=bellavista_db;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```
**Способ Б:** в `Db.cs` изменить `Port` (5433 → 5432, если стандартный) и `Password`.

## 4. Запустить приложение
Нужен **.NET SDK 10**.
```bash
dotnet build RestaurantApp.slnx
dotnet run --project src/Restaurant.UI
```

## Тестовые учётные записи
| Роль | Логин | Пароль |
|------|-------|--------|
| Администратор | admin | admin123 |
| Официант | ivanov / petrov | waiter123 |
| Кухня | kitchen | kitchen123 |
| Клиент | client | client123 |
