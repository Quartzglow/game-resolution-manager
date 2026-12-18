# Game Resolution Manager

Приложение для Windows, которое автоматически переключает разрешение экрана при запуске выбранной игры и возвращает исходный режим после её закрытия.

## Возможности

- Список установленных Steam-игр определяется автоматически; можно добавить и любую другую игру через `.exe`.
- Для каждой игры отдельно выбираются монитор, разрешение и частота обновления.
- Включение/выключение профиля игры и глобальная пауза наблюдателя.
- Кнопки «Применить сейчас» и «Вернуть» для проверки режима без запуска игры.
- Работа в системном трее, автозапуск при входе в Windows.
- Переключение через `ChangeDisplaySettingsEx` с флагом `CDS_FULLSCREEN` — без диалога подтверждения и без записи в реестр.
- Восстановление режима после закрытия игры, в том числе если приложение было перезапущено во время игры.

## Где что лежит

- Установленная программа: `%LOCALAPPDATA%\Programs\GameResolutionManager\GameResolutionManager.exe`
- Ярлык: на рабочем столе — `Game Resolution Manager`
- Настройки: `%LOCALAPPDATA%\GameResolutionManager\config.json`
- Журнал: `%LOCALAPPDATA%\GameResolutionManager\app.log`
- Исходники и сборка: папка этого репозитория
- Автозапуск: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` → `GameResolutionManager`

## Управление

- Закрытие окна крестиком сворачивает приложение в трей — наблюдатель продолжает работать.
- Полный выход — через меню значка в трее → «Выход».
- Чтобы отключить автозапуск, выключите переключатель «Запускать при входе в Windows» в приложении.

## Пересборка

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Требуется только встроенный в Windows .NET Framework 4.x (`csc.exe`). Скрипт собирает `GameResolutionManager.exe`, копирует его в `%LOCALAPPDATA%\Programs\GameResolutionManager` и обновляет ярлык на рабочем столе.

Если иконка `app.ico` отсутствует, её можно пересоздать скриптом `make-icon.ps1` (используется `System.Drawing`).

## Удаление

1. Выйти из приложения через трей → «Выход».
2. Удалить ярлык с рабочего стола, папку `%LOCALAPPDATA%\Programs\GameResolutionManager` и папку `%LOCALAPPDATA%\GameResolutionManager`.
3. Удалить значение `GameResolutionManager` из `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
