# EarTrumpet — динамическая иконка в трее как у Windows

Патч-сборка [EarTrumpet](https://github.com/File-New-Project/EarTrumpet) **1.3.2.0**, в которой иконка в системном трее выглядит и ведёт себя как штатная иконка громкости Windows: меняется в зависимости от уровня громкости и состояния mute.

## Что сделано

Стоковый EarTrumpet показывает одну статичную иконку. В этой сборке `TrayIcon` опрашивает громкость устройства по умолчанию каждые 750 мс и переключает один из четырёх значков:

| Состояние | Иконка |
|---|---|
| Mute или 0% | динамик перечёркнут |
| 1–32% | динамик + 1 волна |
| 33–65% | динамик + 2 волны |
| 66–100% | динамик + 3 волны |

Пороги подобраны по поведению системной иконки Windows 10/11.

Значки отрисованы из штатных глифов `Segoe MDL2 Assets` (`U+E74F`, `U+E993`, `U+E994`, `U+E995`) и упакованы в многомасштабные `.ico` (16/20/24/32/40/48/64 px). Динамик во всех состояниях выровнен по одной базовой точке, поэтому при смене уровня иконка не «прыгает».

## Установка

1. Закройте EarTrumpet (правый клик по иконке → Exit).
2. Скопируйте `EarTrumpet.exe` в папку установки с заменой:
   `C:\Program Files (x86)\Ear Trumpet\EarTrumpet.exe`
3. Запустите EarTrumpet.

`EarTrumpet.Interop.dll` и остальные файлы не меняются — используется ваш существующий установленный EarTrumpet 1.3.2.

## Сборка из исходников

Изменения только в одном файле — `EarTrumpet/TrayIcon.cs`, плюс четыре новых ресурса-иконки в `EarTrumpet.csproj`.

Ключевой фрагмент:

```csharp
private void UpdateVolumeIcon()
{
    var device = _audioDeviceService.GetAudioDevices().FirstOrDefault(x => x.IsDefault);
    if (device.Id == null) return;

    int state;
    if (device.IsMuted)
    {
        state = 0;
    }
    else
    {
        var percent = (int)Math.Round(_audioDeviceService.GetAudioDeviceVolume(device.Id) * 100f);
        if (percent <= 0) state = 0;
        else if (percent <= 32) state = 1;
        else if (percent <= 65) state = 2;
        else state = 3;
    }

    if (state == _lastVolumeState) return;
    _lastVolumeState = state;
    _trayIcon.Icon = _volumeIcons[state];
}
```

Таймер:

```csharp
_volumeTimer = new DispatcherTimer(DispatcherPriority.Background)
{
    Interval = TimeSpan.FromMilliseconds(750)
};
_volumeTimer.Tick += (s, e) => UpdateVolumeIcon();
_volumeTimer.Start();
```

## Важно

- Сборка **x86**, подпись отсутствует (как у оригинала). EarTrumpet не подписан и не имеет строгого имени, поэтому замена exe безопасна.
- Если EarTrumpet обновится штатно, патч будет перезаписан.
- Интерфейс приложения не локализован (сборка без сателлитных ресурсов), сами строки UI берутся из основного `Resources`.
- Файл собран из исходников версии 1.3.2.0 с помощью Roslyn + reference assemblies .NET 4.5.

## SHA-256

```
45A180661B04C1DBEEDEB522341B3E270C4E918EE7BC46753DEA58310EDFA752  EarTrumpet.exe
```

## Лицензия

EarTrumpet распространяется под лицензией MIT — см. [LICENSE](https://github.com/File-New-Project/EarTrumpet/blob/master/LICENSE).
