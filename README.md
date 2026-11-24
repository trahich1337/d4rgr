# Rejoin FPS и Texture Lite

Исходники утилиты для Windows и сборщика редукса. Утилита версии 1.3 и редукс Texture Lite Color v3 собираются отдельно.

## Где править

| Что изменить | Файл |
| --- | --- |
| Окно, кнопки и оформление | `app/App.cs` |
| Пресеты графики, масштаб, поиск настроек GateMP и откат | `app/Profiles.cs` |
| Экспорт встроенного редукса из EXE | `app/ReduxPackage.cs` |
| Какие текстуры облегчать и как снимать верхний mip-уровень | `redux/BuildRedux.cs` |
| Коэффициент насыщенности и верхний предел | `redux/BoostTimecycleColor.py` |
| Манифест и структура RPF-пакета | `redux/AssembleRejoinRedux.cs` |

## Сборка EXE

Открой PowerShell в папке проекта. Для Windows-утилиты нужен .NET Framework 4.8. Скрипт использует системный `csc.exe`.

```powershell
.\Build.ps1 -Target App
```

Утилита соберётся в `dist\RejoinFPS.exe`. Чтобы кнопка экспорта сохраняла встроенный Texture Lite v2, укажи существующий RPF или собери его с параметром `-Variant Lite` и передай путь. Цветной v3 добавляется в Rejoin отдельно через «Свои моды».

```powershell
.\Build.ps1 -Target App -PackagePath '.\dist\texture-lite-v2.rpf'
```

## Сборка редукса

Нужна установленная копия Rejoin с файлами GTA V Legacy. Для цветной версии нужен Python 3 и кэш `game-storage`, который создаёт GateMP. При первой сборке скрипт скачает CodeWalker.Core 1.0.3 и две библиотеки SharpDX 4.2.0 из NuGet.

```powershell
.\Build.ps1 -Target Redux -GameRoot 'D:\Rejoin'
```

Путь к кэшу скрипт ищет рядом с игровой папкой. При другой установке задай его через `-GameStorage`.

```powershell
.\Build.ps1 -Target Redux -GameRoot 'D:\Rejoin' -GameStorage 'D:\client\data\game-storage'
.\Build.ps1 -Target Redux -Variant Lite -GameRoot 'D:\Rejoin'
```

Результат появится в `dist` под именем `texture-lite-color-v3.rpf` или `texture-lite-v2.rpf`. Сборщик читает файлы установленной игры и пишет результаты в папку проекта. Для проверки добавь получившийся RPF через «Модификации → Свои моды → Добавить мод → Файл .rpf».

## Как работать вдвоём

1. Создай закрытый репозиторий GitHub. Загрузи туда содержимое этого архива.
2. В настройках репозитория открой «Collaborators → Add people» и пригласи друга по его логину.
3. Каждый клонирует репозиторий. Перед правками обновляйте локальную копию через `git pull`, сохраняйте изменения коммитами и отправляйте их через `git push`. Если правите один файл одновременно, удобнее работать в отдельных ветках и объединять их через pull request.

В Git храните код и скрипты. Готовые EXE, RPF, кэш сборки и локальные настройки игры исключены через `.gitignore`. Редукс каждый собирает из своей копии игры.
