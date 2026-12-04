# Вклад участников

## M1

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `security-requirements.md`  | Сформулировал требования SR-01-SR-07 | `security-requirements.md` |
| Минимальная техническая основа | Добавил в `src/CampusPass.Api` минимальный запускаемый API к EK1: ASP.NET Core Web API, подключение PostgreSQL через EF Core с начальной миграцией, `GET /health`, `GET /api/events`, Docker Compose для локального запуска; описал запуск и проверку в `PROJECT.md` | `src/CampusPass.Api`, раздел 10 `PROJECT.md` |
| `design-decisions.md` | Собрал `D-01`…`D-05` в единый файл по форме шаблона, свёл файл после двух итераций правок по замечаниям | `design-decisions.md` |

## M2

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `PROJECT.md` | Описал границу продукта, роли и сквозные сценарии CampusPass | `PROJECT.md` |
| `AI_USAGE.md` | Выбрал и обосновал технологический стек с помощью ИИ, зафиксировал проверку выбора | `AI_USAGE.md` |
| Подтверждение после S06 | Подтвердила серверную фильтрацию черновиков по цепочке `T-07 → SR-07 → D-05`; добавила и проверила инварианты создания мероприятия | `S06_EVIDENCE.md`, `tests/CampusPass.Api.Tests/EventValidationTests.cs` |
| Воспроизводимая проверка S08 | Адаптировала каркас S08 к CampusPass: зафиксировала SDK и зависимости, настроила сборку/тесты с CI-свидетельством, образ и Compose-стенд с проверками готовности | `.github/workflows/`, `Dockerfile`, `docker-compose.yml`, `global.json`, `README.md` |
| DAST и реестр S12 | Настроила изолированный анонимный ZAP-проход CampusPass, подтвердила и исправила отсутствие `X-Content-Type-Options`, выполнила повторную проверку и зафиксировала пробел аутентифицированной области | `dast/`, `S12_EVIDENCE.md`, `findings-register.md`, `automated-verification-chain.md` |

## M3

| Результат | Вклад | Проверяемый след |
| --- | --- | --- |
| `THREAD_MODEL.md` | Построил модель угроз: архитектуру, границу доверия TB-01, угрозы T-01–T-07 и приоритетный набор | `THREAD_MODEL.md` |
| `D-05` | Предложил решение по фильтрации мероприятий в состоянии `draft` | `design-decisions.md` |
