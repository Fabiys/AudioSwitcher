<p align="center">
  <img src="assets/app_icon.png" alt="AudioSwitcher icon" width="88" height="88" />
</p>

<h1 align="center">AudioSwitcher v1.2.0</h1>

<p align="center">
  Лёгкая утилита для Windows 10/11: циклическое переключение между 2 и более устройствами вывода звука в один клик — с панели задач, системного трея или по горячей клавише.
</p>

<p align="center">
  <a href="https://github.com/Fabiys/AudioSwitcher/releases/latest"><strong>Скачать последний релиз (v1.2.0)</strong></a>
</p>

---

## Скриншоты

<p align="center">
  <img src="assets/screenshots/taskbar-widget.png" alt="Виджет на панели задач Windows 11" width="680" />
  <br />
  <sub><b>Виджет на панели задач Windows 11:</b> компактная иконка без рамки или кнопка с подписью устройства (размер 12–36 px)</sub>
</p>

<table align="center">
  <tr>
    <td align="center" valign="top" width="44%">
      <img src="assets/screenshots/context-menu.png" alt="Быстрое меню по правому клику" width="380" />
      <br />
      <sub><b>Быстрое меню (ПКМ)</b><br />Список активных выходов, переключение цикла и быстрый доступ к настройкам</sub>
    </td>
    <td align="center" valign="top" width="56%">
      <img src="assets/screenshots/settings.png" alt="Настройки AudioSwitcher" width="500" />
      <br />
      <sub><b>Настройки Fluent UI</b><br />Устройства 2..N, размер и отступ от трея в реальном времени, режим трея и горячая клавиша</sub>
    </td>
  </tr>
  <tr>
    <td align="center" valign="top">
      <img src="assets/screenshots/icons-grid.png" alt="Выбор из 30 значков устройств" width="460" />
      <br />
      <sub><b>30 векторных значков</b><br />Отдельные иконки и цвета для наушников, колонок, ТВ, ЦАП, микрофона и сценариев</sub>
    </td>
    <td align="center" valign="top">
      <img src="assets/screenshots/installer.png" alt="Установщик AudioSwitcher 1.2.0" width="460" />
      <br />
      <sub><b>Установщик v1.2.0</b><br />Автономная установка без прав администратора с сохранением <code>config.json</code></sub>
    </td>
  </tr>
</table>

## Возможности

- **Циклическое переключение между любым числом устройств (2..N)**: добавляйте наушники, колонки, телевизор, монитор, ЦАП и т.д. Отключённые устройства автоматически пропускаются, активным устройство назначается для всех ролей (`Console`, `Multimedia`, `Communications`).
- **30 векторных иконок устройств и сценариев**: выбор в сетке 6×5 с индивидуальной подписью и автоопределением по имени устройства.
- **Виджет на панели задач Windows 10/11**: встраивается в `Shell_TrayWnd` и не исчезает при открытии меню «Пуск».
- **Гибкая настройка внешнего вида с предпросмотром в реальном времени**:
  - включение/отключение виджета на панели задач (с автоматическим переходом на значок в системном трее);
  - компактный режим без рамки (только иконка) или кнопка с подписью;
  - ползунок размера иконки виджета (`12–36 px`);
  - ползунок отступа от системного трея (`0–600 px`) или свободное перетаскивание;
  - глобальная горячая клавиша и автозапуск вместе с Windows.
- **Современный Fluent-интерфейс и фирменная иконка** во всех окнах, системном трее, меню, установщике и деинсталляторе.
- **Автономный установщик и деинсталлятор v1.2.0** (`AudioSwitcherSetup.exe` и `Uninstall.exe`) без прав администратора, с сохранением `config.json` при обновлении.

## Сборка из исходников

Требуется только встроенный в Windows компилятор .NET Framework 4.x (`csc.exe`, без сторонних SDK и зависимостей):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Скрипт сгенерирует `app.ico` из [assets/app_icon.png](assets/app_icon.png) и соберёт:
- `AudioSwitcher.exe` — основное приложение
- `Uninstall.exe` — деинсталлятор
- `AudioSwitcherSetup.exe` — единый установщик со встроенными ресурсами

## Параметры командной строки

- `AudioSwitcher.exe --list` — показать список активных устройств воспроизведения
- `AudioSwitcher.exe --toggle` — переключить на следующее активное устройство и выйти
- `AudioSwitcher.exe --verify` — проверка конфигурации, рендера, всех 30 иконок и Core Audio COM
- `AudioSwitcherSetup.exe /S [/D="<путь>"]` — тихая установка (сохраняет существующий `config.json`)
- `Uninstall.exe /S` — тихое удаление
