# TaskManager

Навчальна інформаційна система для обліку особистих завдань. Серверну частину реалізовано на C# з використанням ASP.NET Core Minimal API. Дані зберігаються у SQLite. Вебінтерфейс реалізовано на HTML, CSS та JavaScript.

## Функціональні можливості

- створення завдання з назвою та описом;
- перегляд переліку завдань;
- зміна стану завдання між «не виконано» та «виконано»;
- видалення завдання;
- перевірка стану застосунку через `/health`.

## Технології

- .NET 10 / C#;
- ASP.NET Core Minimal API;
- SQLite через `Microsoft.Data.Sqlite`;
- Docker та Docker Compose;
- NGINX як reverse proxy;
- GitHub Actions для перевірки збірки, smoke test і публікації образу;
- Docker Hub як реєстр образів.

## Локальний запуск

Потрібен Docker Desktop або Docker Engine з Compose plugin.

```bash
docker compose up --build -d
```

Вебінтерфейс: <http://localhost:8080>

Перевірка стану:

```bash
curl http://localhost:8080/health
docker compose ps
docker compose logs -f app
```

Зупинення контейнерів без видалення даних:

```bash
docker compose down
```

Повне очищення, включно з базою даних у томі (ця дія видаляє збережені записи):

```bash
docker compose down -v
```

## Публікація образу в Docker Hub

1. Створити репозиторій `taskmanager` у Docker Hub.
2. У GitHub-репозиторії відкрити Settings → Secrets and variables → Actions.
3. Додати секрети `DOCKERHUB_USERNAME` і `DOCKERHUB_TOKEN`.
4. Завантажити код у гілку `main`.
5. Перевірити виконання workflow у вкладці Actions.

Workflow виконує відновлення залежностей, збірку .NET-проєкту, побудову Docker-образу, запуск контейнера та перевірку `/health`. Після успішної перевірки для push у `main` образ публікується у Docker Hub з тегами `latest` і повним SHA коміту.

## Повторне розгортання на Docker-хості

Після публікації образу для запуску на іншому хості потрібно скопіювати `compose.deploy.yaml`, каталог `nginx` і `.env.example` на Docker-хост. Створити `.env` на основі `.env.example`, указати власне ім’я користувача Docker Hub та тег образу. Для приватного репозиторію виконати `docker login`. Далі виконати:

```bash
docker compose -f compose.deploy.yaml pull
docker compose -f compose.deploy.yaml up -d
```

У production-конфігурації збірка локально не виконується: Compose завантажує готовий образ із Docker Hub.

## Склад проєкту

```text
TaskManager/
├── .github/workflows/ci.yml
├── nginx/default.conf
├── wwwroot/index.html
├── Dockerfile
├── .dockerignore
├── compose.yaml
├── compose.deploy.yaml
├── .env.example
├── Program.cs
└── TaskManager.csproj
```

## Важливо для звіту

Не вказувати час виконання pipeline, кількість успішних тестів або факт публікації образу до фактичного виконання. Ці результати потрібно зняти зі свого середовища та внести у відповідні місця курсової роботи.
