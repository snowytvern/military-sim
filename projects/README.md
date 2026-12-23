# Общее приложение

[Program.cs](src/Program.cs) содержит главное меню и запускает сервер, клиент и тренировку. [MilitarySim.csproj](src/MilitarySim.csproj) включает исходники из обоих каталогов modules. Параметр StartupObject выбирает общую точку входа Program.

Запуск из корня проекта в текущей версии — `dotnet run --project projects/src`. Требуется .NET SDK 9.

[Режимы игры и команды](../README.md) · [Описание модулей](../modules/README.md)

[Реализация и проверка запуска](docs/implementation.md) · [Общий отчёт](../docs/README.md)
