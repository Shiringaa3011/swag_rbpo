# S12: динамическая проверка CampusPass

DAST запускается профилем Compose `dast` в изолированной сети. Перед запуском выполните `docker compose up -d --build --wait`; затем `docker compose --profile dast run --rm zap-anon`.

Исходный проход выявил ZAP rule `10021` на публичной поверхности. В `Program.cs` добавлен `X-Content-Type-Options: nosniff`; повторный проход rule `10021` не содержит. Raw-отчёты до и после сохранены в `s12-evidence/`.

Подробное решение — в `findings-register.md`, цепочка — в `automated-verification-chain.md`. Финальные отчёты и условия их воспроизведения сохранены в [`reports/s12/final/`](reports/s12/final/).

## Финальная повторная проверка — 05.12.2026

- Стенд: Docker Compose; API опубликован только на `127.0.0.1`; ZAP и PostgreSQL находятся в изолированной сети `campuspass_internal`.
- Команды: `docker compose up -d --build --wait`, затем поочерёдно `docker compose --profile dast run --rm zap-anon` и `docker compose --profile dast run --rm zap-auth`.
- Результат: оба Automation Plan завершились с exit code `0`; в [`anon.json`](reports/s12/final/anon.json) и [`auth.json`](reports/s12/final/auth.json) нет alerts.
- Auth-план выполнил шесть GET-сценариев с проверкой ответов: четыре `200` для `alice`/`bob` и два `401` для отсутствующей и неизвестной личности. Каждый сценарий перечислен в [`dast/plan-auth.yaml`](dast/plan-auth.yaml).
- ZAP запускается с параметром `-silent`. Он отключает необязательные call-home обращения сканера; в изолированной сети они прежде давали ложные счётчики `insight.network.failure` и `insight.log.error`. В финальных отчётах таких insights нет.
- Область: пассивный анализ GET-маршрутов. Это доказательство корректной проверки заявленной поверхности, но не заменяет active scan или production-аутентификацию.

## Независимая повторная проверка — 02.12.2026

Автор: Мария Юркевич.

- Commit: de259dc1fafebc63677468ad4745dacd512e5753
- Image ID приложения: sha256:0c8c9953874c796c5681baf35dda5cf9193f2f2f9f18a8fbb3a87f16878a3f9c
- Image ID ZAP: sha256:d0fa70b1d435b883ed66ab97f8b50a5406dc75e9fbaeef80a8884293c8f9437c
- Стенд: Docker Compose, изолированная сеть.
- ZAP Automation Plan: успешно выполнен.
- Проверены GET /health, /info, /api/events.
- Количество alerts: 0.
- Ручная проверка /health: HTTP 200 OK.
- X-Content-Type-Options: nosniff присутствует.
- Исправление F-01 подтверждено повторно.
- Отчеты: s12-evidence/after/anon.json и health.txt (локально).
- Ограничение: проверена только публичная поверхность API.


## Повторные DAST-прогоны — 05.12.2026

### Исторический аутентифицированный проход

- Commit, указанный в метаданных: `d3a02da54dfdc78639ec7551d5227b05ec9e9526`.
- Рабочее дерево: `clean` по `reports/s12/run-metadata.txt`.
- План: `dast/plan-auth.yaml`; команда: `docker compose up -d --build --wait; docker compose --profile dast run --rm zap-auth`.
- Идентичности: `alice`, `bob`; негативные случаи: без `X-User` и неизвестный `mallory`; ожидаемые коды указаны в плане.
- ZAP: `2.17.1`; образ `zaproxy/zap-stable`, digest `sha256:d0fa70b1d435b883ed66ab97f8b50a5406dc75e9fbaeef80a8884293c8f9437c`.
- Exit code: `0`; alerts: `0`.
- Ограничение отчёта: `insight.network.failure = 53`, `insight.log.error = 6`, `insight.endpoint.total = 2`. Сам JSON не показывает фактический статус каждого из четырёх requestor-запросов. Поэтому exit code `0` и отсутствие alerts не доказывают, что все ожидаемые `200`/`401` ответы были получены.

### Исторический анонимный проход

- Commit, указанный в метаданных: `40cf9f94a91f1d01c14cd028d0b07bda8267b461`.
- Рабочее дерево кода: `clean` по `reports/s12/run-metadata.txt`.
- План: `dast/plan-anon.yaml`; команда: `docker compose up -d --build --wait; docker compose --profile dast run --rm zap-anon`.
- ZAP: `2.17.1`; тот же digest образа, что указан выше.
- Exit code: `0`; alerts: `0`.
- Ограничение отчёта: `insight.network.failure = 51`, `insight.log.error = 15`. Следовательно, этот результат тоже требует проверки журналов и подтверждения, что запланированные URL действительно были доступны.

### Важное замечание о версиях и расположении отчётов

Два исторических прогона 05.12.2026 относятся к разным commit (`d3a02da…` и `40cf9f9…`), поэтому они не используются как единое свидетельство финального кандидата. Они оставлены для аудита. Их прежние сетевые ошибки объяснены call-home обращениями самого ZAP; финальный повторный прогон выше выполнен с `-silent` и является актуальным свидетельством.

Финальные планы записывают результат непосредственно в `/evidence/s12/final`, который соответствует `reports/s12/final/` в репозитории. Исторические отчёты сохранены отдельно в `reports/s12/`.
