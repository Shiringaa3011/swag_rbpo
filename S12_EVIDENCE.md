# S12: динамическая проверка CampusPass

DAST запускается профилем Compose `dast` в изолированной сети. Перед запуском выполните `docker compose up -d --build --wait`; затем `docker compose --profile dast run --rm zap-anon`.

Исходный проход выявил ZAP rule `10021` на публичной поверхности. В `Program.cs` добавлен `X-Content-Type-Options: nosniff`; повторный проход rule `10021` не содержит. Raw-отчёты до и после хранятся локально в `s12-evidence/` и намеренно не коммитятся.

Подробное решение — в `findings-register.md`, цепочка — в `automated-verification-chain.md`. Аутентифицированной области в текущем API нет; это зафиксированный пробел, а не успешный auth-проход.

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
