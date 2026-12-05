# Финальные DAST-артефакты

Эти отчёты получены 05.12.2026 для финального кандидата EK3 командой:

```sh
docker compose up -d --build --wait
docker compose --profile dast run --rm zap-anon
docker compose --profile dast run --rm zap-auth
```

Оба плана завершились с кодом `0` и не содержат ZAP alerts. Для auth-плана Automation Framework выполнил шесть запросов: четыре ожидают `200` (`alice` и `bob`), два — `401` (без личности и `mallory`).

ZAP запускается с `-silent`: стенд намеренно изолирован от интернета, а этот параметр отключает необязательные обращения сканера к сервисам ZAP. Поэтому в отчётах отсутствуют прежние ложные `insight.network.failure` и `insight.log.error`, не относящиеся к API CampusPass.

Область проверки остаётся ограниченной пассивным анализом и GET-маршрутами, указанными в `dast/plan-*.yaml`.
