# Evidence Index

## Рассматриваемая версия

- Кандидат: тег `ek3` (полный хэш указан в сдаче). Код и конфигурация (`src/`, `tests/`, `scripts/`, `dast/`, `.github/`, `Dockerfile`, `docker-compose.yml`, `global.json`) совпадают с `dad4897`; последующие коммиты меняют только документацию и отчёты. Любое изменение этих путей требует повторить проверки по таблице ниже.
- Образ и стенд: Docker Compose, API на `127.0.0.1`, PostgreSQL и ZAP в `campuspass_internal`. Runtime-образ закреплён в [`Dockerfile`](Dockerfile).
- Сводный реестр: [`findings-register.md`](findings-register.md).
- Решение о выпуске: ещё не создано; этот индекс не означает готовность к выпуску.

## Версии свидетельств

| Свидетельство | Проверенная версия | Применимо к кандидату `992ad38` | Основание |
| --- | --- | --- | --- |
| S07: цепочки C1–C4 | `992ad38` | да | тесты запущены на кандидате: 19/19, прогон CI `<ссылка>` |
| S08 Build and test (тесты, SR-01…SR-07) | `992ad38` | да | прогон CI `<ссылка>`, TRX `reports/s08/<имя>.trx` |
| S09: Semgrep и Gitleaks | `de9ce56` | да, для `src` | `git diff de9ce56 992ad38 -- src` пуст; после `de9ce56` менялись только тесты и документы; повторять при изменении кода или правил |
| S11: SBOM, SCA, образ | `dad4897` | да | Dockerfile, `global.json`, `packages.lock.json` и `docker-compose.yml` без изменений (проверено `git diff`); при необходимости перезапуск на кандидате |
| S12: DAST анонимный | `<commit, на котором запускали>` | да | `reports/s12/anon.json`, метаданные в `run-metadata.txt` |
| S12: DAST аутентифицированный (пассивный) | `<commit>` | да | `reports/s12/auth.json`; границы: только GET, без активных проверок |

## Ключевые цепочки

| ID | Какое свойство подтверждаем, связи с T/SR/D | Фактическое свидетельство для версии | Вывод, ограничение или разрыв |
| --- | --- | --- | --- |
| E-01 | `T-01`–`T-07` → `SR-01`–`SR-07` → `D-01`–`D-05`: сервер не доверяет ID из запроса, проверяет владельца, вместимость, дубликаты и видимость черновиков. | Код и интеграционные тесты добавлены в `9c40029`; соответствие тестов приведено в [`PROJECT.md`](PROJECT.md). [S08 Build and test](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47438366622) успешно выполнил restore, build и test для `dad4897`. | CI подтверждает запуск тестового набора для версии. Учебная идентификация `X-User` не заменяет полноценную парольную аутентификацию; конкурентная проверка ограничена десятью повторами. |
| E-02 | S09: статический анализ и поиск секретов для кода и истории. | [`reports/s09-rerun/run-metadata.txt`](reports/s09-rerun/run-metadata.txt), [`semgrep.json`](reports/s09-rerun/semgrep.json), [`gitleaks-history.json`](reports/s09-rerun/gitleaks-history.json) для `de9ce56`; решения — F-04 и F-05. | Semgrep не выдал сигналов, Gitleaks не нашёл секретов в доступной истории. `de9ce56` предшествует `dad4897`; для новой функциональности нужен повторный запуск перед RC. |
| E-03 | S11: состав образа, SCA и сканирование образа; F-03. | [`S11_EVIDENCE.md`](S11_EVIDENCE.md), [`scripts/s11-scan.sh`](scripts/s11-scan.sh), [S11 Supply-chain checks](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47438366630) для `dad4897`. | Workflow сформировал SBOM и успешно завершился; он завершился бы ошибкой при неисправленных `HIGH`/`CRITICAL`. Артефакт хранится в Actions 30 дней и должен быть скачан для RC. |
| E-04 | S12: публичная HTTP-поверхность и исправление F-01. | [`automated-verification-chain.md`](automated-verification-chain.md), [`S12_EVIDENCE.md`](S12_EVIDENCE.md), raw-отчёты `s12-evidence/before/anon.json` и `s12-evidence/after/anon.json` для `de259dc`. | Заголовок `X-Content-Type-Options: nosniff` подтверждён повторным проходом. Аутентифицированный DAST после появления `X-User` не выполнен: F-02 остаётся открытой. |

Результат относится к версии до добавления ядра и к кандидату неприменим; повторный проход (анонимный и с `X-User`) выполняется на кандидате.

## Пробелы и проверка воспроизводимости

- Нет Release Decision и зафиксированного Release Candidate. До выпуска нужно повторить S09 для RC, скачать S11-артефакт для его SHA и выполнить auth-DAST для `alice` и `bob`.
- S07: запустить PostgreSQL по инструкции в [`README.md`](README.md), задать `CAMPUSPASS_TEST_PG` и выполнить `dotnet test tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj`. Ожидаемый результат — все тесты проходят без `Skipped`; CI-свидетельство для `dad4897` приведено в E-01.
- S11: выполнить `bash scripts/s11-scan.sh`. Ожидаемый результат — `Evidence/s11/` содержит CycloneDX SBOM и JSON двух проверок, а команда завершится успешно.
- S12: выполнить команды из [`S12_EVIDENCE.md`](S12_EVIDENCE.md) и добавить auth-план до принятия решения о выпуске.
- Любое изменение C#-кода, Dockerfile, зависимостей или области DAST требует пересмотра соответствующей строки и повторной проверки.
