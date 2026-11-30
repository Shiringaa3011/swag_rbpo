# S12: динамическая проверка CampusPass

DAST запускается профилем Compose `dast` в изолированной сети. Перед запуском выполните `docker compose up -d --build --wait`; затем `docker compose --profile dast run --rm zap-anon`.

Исходный проход выявил ZAP rule `10021` на публичной поверхности. В `Program.cs` добавлен `X-Content-Type-Options: nosniff`; повторный проход rule `10021` не содержит. Raw-отчёты до и после хранятся локально в `s12-evidence/` и намеренно не коммитятся.

Подробное решение — в `findings-register.md`, цепочка — в `automated-verification-chain.md`. Аутентифицированной области в текущем API нет; это зафиксированный пробел, а не успешный auth-проход.
