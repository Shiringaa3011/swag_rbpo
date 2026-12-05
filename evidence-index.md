# Evidence Index

## Рассматриваемая версия

- Кандидат: commit с этим документом, помеченный тегом `ek3`. Исходный код и конфигурация совпадают с `44f931e`; последующие изменения добавляют только первичные отчёты и документы. Любое изменение `src/`, `tests/`, `scripts/`, `dast/`, `.github/`, `Dockerfile`, `docker-compose.yml` или `global.json` требует повторить проверки по таблице ниже.
- Образ и стенд: Docker Compose, API на `127.0.0.1`, PostgreSQL и ZAP в `campuspass_internal`. Runtime-образ закреплён в [`Dockerfile`](Dockerfile).
- Сводный реестр: [`findings-register.md`](findings-register.md).
- Решение о выпуске: [`release-decision.md`](release-decision.md).

## Версии свидетельств

| Свидетельство | Проверенная версия | Применимо к кандидату `ek3` | Основание |
| --- | --- | --- | --- |
| S07: цепочки C1–C4 | `992ad38` | да | [S08 CI](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47561185579) успешно проверил тот же код и тесты на `44f931e` |
| S08 Build and test (тесты, SR-01…SR-07) | `44f931e` | да | [успешный прогон](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47561185579); TRX — артефакт `s08-evidence-44f931e-1` |
| S09: Semgrep и Gitleaks | `de9ce56` | да, для `src` | `src/` не менялся до `44f931e`; после S09 менялись тестовая фабрика и DAST-конфигурация. Повторить при изменении C#-кода или правил |
| S11: SBOM, SCA, образ | `67f7317` | да | [успешный S11](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47563812007); первичные [SBOM](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/campuspass.sbom.cdx.json), [SCA](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/dependencies.json) и [scan образа](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/image.json) сохранены в репозитории |
| S12: DAST анонимный | `40cf9f9` | да | `reports/s12/anon.json`, `reports/s12/run-metadata.txt`; после запуска код и конфигурация не менялись |
| S12: DAST аутентифицированный (пассивный) | `d3a02da` | да, частично | `reports/s12/auth.json`, `dast/plan-auth.yaml`; только GET, без активных проверок, 53% сетевых ошибок |

## Ключевые цепочки

| ID | Какое свойство подтверждаем, связи с T/SR/D | Фактическое свидетельство для версии | Вывод, ограничение или разрыв |
| --- | --- | --- | --- |
| E-01 | `T-01`–`T-07` → `SR-01`–`SR-07` → `D-01`–`D-05`: сервер не доверяет ID из запроса, проверяет владельца, вместимость, дубликаты и видимость черновиков. | Код и интеграционные тесты добавлены в `9c40029`; соответствие тестов приведено в [`PROJECT.md`](PROJECT.md). [S08 Build and test](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47561185579) успешно выполнил restore, build и test для `44f931e`. | CI подтверждает запуск тестового набора для версии. Учебная идентификация `X-User` не заменяет полноценную парольную аутентификацию; конкурентная проверка ограничена десятью повторами. |
| E-02 | S09: статический анализ и поиск секретов для кода и истории. | [`reports/s09-rerun/run-metadata.txt`](reports/s09-rerun/run-metadata.txt), [`semgrep.json`](reports/s09-rerun/semgrep.json), [`gitleaks-history.json`](reports/s09-rerun/gitleaks-history.json) для `de9ce56`; решения — F-04–F-06. | Semgrep не выдал сигналов, Gitleaks не нашёл секретов в доступной истории. Исходный C#-код сохраняет применимость результата; при его изменении нужен повторный запуск. |
| E-03 | S11: состав образа, SCA и сканирование образа; F-03. | [`S11_EVIDENCE.md`](S11_EVIDENCE.md), [`scripts/s11-scan.sh`](scripts/s11-scan.sh), [S11 Supply-chain checks](https://github.com/Shiringaa3011/swag_rbpo/actions/runs/47563812007) и сохранённые [SBOM](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/campuspass.sbom.cdx.json), [SCA](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/dependencies.json), [scan образа](reports/s11/ek3/s11-evidence-67f73173b5a8be3d1aa9cf88eb83d5b1cb225bc8-1/image.json). | Workflow сформировал SBOM и успешно завершился; он завершился бы ошибкой при неисправленных `HIGH`/`CRITICAL`. |
| E-04 | S12: публичная и учебно-аутентифицированная HTTP-поверхность. | [`s12-evidence/before/anon.json`](s12-evidence/before/anon.json), [`s12-evidence/after/anon.json`](s12-evidence/after/anon.json), [`reports/s12/anon.json`](reports/s12/anon.json), [`reports/s12/auth.json`](reports/s12/auth.json), планы в `dast/`. | Заголовок `X-Content-Type-Options: nosniff` подтверждён повторным проходом. Auth-DAST содержит шесть GET-запросов: четыре ожидают `200`, два — `401`; сетевые ошибки не позволяют считать покрытие полным, F-02 остаётся открытой. |

## Пробелы и проверка воспроизводимости

- Release Decision допускает только учебную демонстрацию. Для внешнего выпуска нужно устранить F-02, повторить auth-DAST без сетевых ошибок и принять новое решение.
- S07: запустить PostgreSQL по инструкции в [`README.md`](README.md), задать `CAMPUSPASS_TEST_PG` и выполнить `dotnet test tests/CampusPass.Api.Tests/CampusPass.Api.Tests.csproj`. Ожидаемый результат — все тесты проходят без `Skipped`; CI-свидетельство для `44f931e` приведено в E-01.
- S11: выполнить `bash scripts/s11-scan.sh`. Ожидаемый результат — `Evidence/s11/` содержит CycloneDX SBOM и JSON двух проверок, а команда завершится успешно.
- S12: выполнить команды из [`S12_EVIDENCE.md`](S12_EVIDENCE.md), сохранить stdout/stderr и `zap.log`, затем повторить auth-план до чистого результата.
- Любое изменение C#-кода, Dockerfile, зависимостей или области DAST требует пересмотра соответствующей строки и повторной проверки.
