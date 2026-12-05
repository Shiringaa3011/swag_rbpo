# Вклад участников

## Связь личного вклада с требованиями EK3

- **M1:** цепочка подтверждения свойства `S07-C4` в `S07_EVIDENCE.md`; автоматизированная проверка S09 кандидата `AVC-S09-02` в `S09_EVIDENCE.md`.
- **M2:** цепочка подтверждения свойства `S07-C2` в `S07_EVIDENCE.md`; автоматизированная проверка S11 (SBOM, SCA и образ) в `S11_EVIDENCE.md`.
- **M3:** цепочка подтверждения свойства `S07-C3` в `S07_EVIDENCE.md`; автоматизированная проверка S09 (`AVC-S09-01`) в `S09_EVIDENCE.md`.

## M1

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `security-requirements.md`  | Сформулировал требования SR-01-SR-07 | `security-requirements.md` |
| Минимальная техническая основа | Добавил в `src/CampusPass.Api` минимальный запускаемый API к EK1: ASP.NET Core Web API, подключение PostgreSQL через EF Core с начальной миграцией, `GET /health`, `GET /api/events`, Docker Compose для локального запуска; описал запуск и проверку в `PROJECT.md` | `src/CampusPass.Api`, раздел 10 `PROJECT.md` |
| `design-decisions.md` | Собрал `D-01`…`D-05` в единый файл по форме шаблона, свёл файл после двух итераций правок по замечаниям | `design-decisions.md` |
| Функциональное ядро и серверный контроль доступа (S07) | Добавила учебную идентификацию `X-User` по серверному справочнику, создание, редактирование и публикацию мероприятий, регистрацию и отмену, список участников для автора, миграцию `AddUsersAndRegistrations`; реализовала D-01…D-05 в коде. Запустила интеграционные тесты на PostgreSQL (19 из 19), проверила стенд вручную. Код подготовлен с помощью ИИ, см. `AI_USAGE.md` | [commit `9c40029`](https://github.com/Shiringaa3011/swag_rbpo/commit/9c40029), [PR #4](https://github.com/Shiringaa3011/swag_rbpo/pull/4), [S08 CI для `67f7317`](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47563812106), `src/CampusPass.Api/`, `tests/CampusPass.Api.Tests/Integration/`, `api-examples.http` |
| Исправление воспроизводимости стенда | Выявила, что единственная сеть `internal: true` блокирует публикацию порта на хост; добавила сеть `campuspass_public` для `api`, оставив БД и ZAP в изолированной сети | `docker-compose.yml`, PR #4 |
| Слияние веток | Разрешила конфликты и слила PR #1, #2, #4, #5 | история `main` |
| S09: повторная проверка кандидата | Запустила Semgrep и Gitleaks на commit `de9ce56`, исправила команду Gitleaks (`git .` вместо `--source`), записала метаданные и сохранила отчёты | `reports/s09-rerun/`, commit `dad4897`, `S09_EVIDENCE.md` (AVC-S09-02) |

## M2

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `PROJECT.md` | Описал границу продукта, роли и сквозные сценарии CampusPass | `PROJECT.md` |
| `AI_USAGE.md` | Выбрал и обосновал технологический стек с помощью ИИ, зафиксировал проверку выбора | `AI_USAGE.md` |
| Подтверждение после S06 | Подтвердила серверную фильтрацию черновиков по цепочке `T-07 → SR-07 → D-05`; добавила и проверила инварианты создания мероприятия | `S06_EVIDENCE.md`, `tests/CampusPass.Api.Tests/EventValidationTests.cs` |
| Воспроизводимая проверка S08 | Адаптировала каркас S08 к CampusPass: зафиксировала SDK и зависимости, настроила сборку/тесты с CI-свидетельством, образ и Compose-стенд с проверками готовности | `.github/workflows/`, `Dockerfile`, `docker-compose.yml`, `global.json`, `README.md` |
| S11: SBOM, SCA и проверка образа | Добавила workflow `S11 Supply-chain checks`, скрипт `scripts/s11-scan.sh` (CycloneDX SBOM, проверка зависимостей и образа), обновила runtime-образ до `aspnet:10.0.15` по результату проверки, описала правило решения | `.github/workflows/s11-supply-chain.yml`, `scripts/s11-scan.sh`, `S11_EVIDENCE.md`, `Dockerfile`, PR #5 |
| DAST и реестр S12 | Настроила изолированный анонимный ZAP-проход CampusPass, подтвердила и исправила отсутствие `X-Content-Type-Options`, выполнила повторную проверку и зафиксировала пробел аутентифицированной области | `dast/`, `S12_EVIDENCE.md`, `findings-register.md`, `automated-verification-chain.md` |

## M3

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `THREAD_MODEL.md` | Построил модель угроз: архитектуру, границу доверия TB-01, угрозы T-01–T-07 и приоритетный набор | `THREAD_MODEL.md` |
| `D-05` | Предложил решение по фильтрации мероприятий в состоянии `draft` | `design-decisions.md` |
| Дополнительные проверки S06 | Добавила два теста серверной фильтрации черновиков для `GET /api/events`; выполнила запуск тестов на .NET 10, зафиксировала результаты и ограничения проверки | `tests/CampusPass.Api.Tests/EventVisibilityM3Tests.cs`, `S06_EVIDENCE.md`, PR #1 |
| S09 | Проверила код через Semgrep и историю Git через Gitleaks, повторила сканирование, запустила тесты и сохранила отчёты с описанием ограничений | `S09_EVIDENCE.md`, `findings-register.md`, `reports/s09/`, PR #2 |
| S12: независимая повторная проверка DAST | Развернула изолированный стенд, повторила ZAP-сканирование, подтвердила отсутствие alerts, вручную проверила HTTP 200 и заголовок `nosniff`, зафиксировала версии образов и результаты | `S12_EVIDENCE.md`, commits `844925d`, `c0f9584` |
