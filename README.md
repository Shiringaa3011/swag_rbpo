# swag_rbpo — CampusPass

Проект по РБПО.

- [`PROJECT.md`](PROJECT.md) — паспорт проекта
- [`security-requirements.md`](security-requirements.md) — требования безопасности `SR-*`
- [`THREAD_MODEL.md`](THREAD_MODEL.md) — модель угроз `T-*`
- [`design-decisions.md`](design-decisions.md) — проектные решения безопасности `D-*`
- [`S06_EVIDENCE.md`](S06_EVIDENCE.md) — подтверждение серверной валидации мероприятия
- [`api-examples.http`](api-examples.http) — примеры запросов к API (VS Code, REST Client)
- [`S07_EVIDENCE.md`](S07_EVIDENCE.md) — цепочки подтверждения контроля доступа SR-01…SR-07
- [`S09_EVIDENCE.md`](S09_EVIDENCE.md) — S09: проверка SAST и истории Git на секреты, первичные результаты и ограничения
- [`S11_EVIDENCE.md`](S11_EVIDENCE.md) — SBOM, SCA и проверка контейнерного образа
- [`S12_EVIDENCE.md`](S12_EVIDENCE.md) — DAST CampusPass и повторная проверка
- [`findings-register.md`](findings-register.md) — единый реестр находок и пробелов проверок
- [`evidence-index.md`](evidence-index.md) — связи требований, проверок и первичных свидетельств
- [`release-decision.md`](release-decision.md) — критерий допуска и решение по кандидату `ek3`
- [`automated-verification-chain.md`](automated-verification-chain.md) — цепочка DAST-исправления
- [`CONTRIBUTIONS.md`](CONTRIBUTIONS.md) — вклад участников
- [`AI_USAGE.md`](AI_USAGE.md) — использование генеративного ИИ

## S08: сборка, тесты и стенд

Требуются .NET SDK, совместимый с [`global.json`](global.json), и Docker с Compose.

### Локальная сборка и тесты

```powershell
dotnet restore tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj --locked-mode
dotnet build tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj --configuration Release --no-restore
dotnet test tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj --configuration Release --no-build --no-restore --logger "trx;LogFileName=s08-tests.trx" --results-directory TestResults
```

### Compose-стенд

```powershell
Copy-Item .env.example .env
docker compose config --quiet
docker compose up --build --wait --wait-timeout 180
```

Для macOS/Linux первая команда: `cp .env.example .env`.

Проверка работоспособности:

```powershell
Invoke-RestMethod http://localhost:8080/health
Invoke-RestMethod http://localhost:8080/info
Invoke-RestMethod http://localhost:8080/api/events
docker compose ps
docker compose exec api dotnet CampusPass.Api.dll --healthcheck
```

Ожидается: оба сервиса имеют статус `healthy`; `/health` возвращает `status=ok` и `database=ok`; `/info` — `label=campuspass-compose`; `/api/events` содержит демо-мероприятие.

Параметр `APP_LABEL` в `.env` — публичная настройка. Измените его, повторите `docker compose up --build --wait --wait-timeout 180` и сверьте ответ `/info`. Значения PostgreSQL в `.env.example` предназначены только для изолированного локального стенда.

`api` опубликован только на `127.0.0.1` через сеть `campuspass_public`; PostgreSQL и ZAP находятся в изолированной сети `campuspass_internal` без выхода наружу.

Остановка без удаления данных: `docker compose down`. Полный сброс учебной базы: `docker compose down --volumes`.

### GitHub Actions

- `S08 Build and test` запускается для push, pull request и вручную. Он сохраняет TRX, опубликованное приложение и `checked_commit` в артефакте `s08-evidence-*`.
- `S08 Container check` запускается вручную и проверяет Compose-стенд, HTTP-ответы, непривилегированного пользователя образа и отсутствие `.env` в контейнере.

Фактический статус GitHub Actions подтверждается только прогоном после публикации изменений; локальные тесты его не заменяют.

## S07: контроль доступа и интеграционные тесты

Проверки SR-01…SR-07 запускают приложение целиком на реальном PostgreSQL. Подключение задаётся переменной `CAMPUSPASS_TEST_PG` (любая база сервера; тесты создают и удаляют собственную). Без неё интеграционные тесты пропускаются.

```powershell
docker run -d --name cp-test-pg -e POSTGRES_PASSWORD=test -p 5433:5432 postgres:17
$env:CAMPUSPASS_TEST_PG = "Host=localhost;Port=5433;Database=postgres;Username=postgres;Password=test"
dotnet test tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj
docker rm -f cp-test-pg
```

Ожидается: все тесты пройдены, ни одного `Skipped`. В CI (`S08 Build and test`) используется сервис `postgres`. Идентичность задаётся заголовком `X-User` (`alice`, `bob`, `carol`), см. раздел 11 `PROJECT.md` и `api-examples.http`.

## S11: зависимости и контейнерный образ

`S11 Supply-chain checks` создаёт CycloneDX SBOM, проверяет зависимости и образ на неиспраленные уязвимости уровней `HIGH` и `CRITICAL`, затем сохраняет результаты в артефакте GitHub Actions. Локальный запуск:

```bash
bash scripts/s11-scan.sh
```

Подробности, состав свидетельств и правило обработки находок — в [`S11_EVIDENCE.md`](S11_EVIDENCE.md).
