<a href="https://param0.github.io/QmiPhone/?lang=ru"><img src="docs/img/keypad-ru.webp" width="100%" alt="QmiPhone: звонки и SMS в Windows"></a>

# QmiPhone

Нативная звонилка на WinUI 3 для устройств с Windows и сотовым модемом Qualcomm QMI: набор номера, входящие и исходящие вызовы, переписка по SMS, контакты и работа в фоне.

**[Скачать](../../releases/latest)** &nbsp;·&nbsp; **[Попробовать в браузере](https://param0.github.io/QmiPhone/?lang=ru#try)** &nbsp;·&nbsp; [Страница проекта](https://param0.github.io/QmiPhone/?lang=ru) &nbsp;·&nbsp; [In English](README.md)

## Зачем это нужно

### Настоящие звонки через модем

Когда приходит вызов, QmiPhone просыпается из трея, включает экран, показывает крупную карточку абонента и даёт ответить, сбросить или отправить быстрый SMS-ответ одним касанием. Во время разговора под рукой выключение микрофона, громкая связь, регулировка громкости и тональный набор (DTMF) для голосовых меню.

### SMS-чаты и контакты под рукой

Сообщения собираются в привычные диалоги по контактам, приходят даже когда окно закрыто и сохраняются локально. Контакты можно завести прямо в приложении — имена сразу подставляются в историю вызовов, SMS и карточки входящих.

### Дружба с играми и полноэкранными окнами

Если рядом запущен WinBar из комплекта WinDeck, входящий звонок или SMS выплывает аккуратной верхней плашкой поверх игры, не сворачивая её на рабочий стол. А в обычном режиме работает как родное приложение Windows 11 на WinUI 3.

## Интерфейс

<p>
<img src="docs/img/incoming-ru.webp" width="49.4%" alt="Входящий вызов">
<img src="docs/img/talk-ru.webp" width="49.4%" alt="Экран разговора">
</p>
<p>
<img src="docs/img/chat-ru.webp" width="49.4%" alt="Переписка по SMS">
<img src="docs/img/recents-ru.webp" width="49.4%" alt="Недавние звонки">
</p>
<p>
<img src="docs/img/contacts-ru.webp" width="49.4%" alt="Контакты">
<img src="docs/img/settings-ru.webp" width="49.4%" alt="Параметры">
</p>

На [странице проекта](https://param0.github.io/QmiPhone/?lang=ru#try) можно покликать рабочую копию прямо в браузере, ничего не скачивая.

## Возможности

- Интерфейс на WinUI 3 / Windows App SDK: нативная тёмная тема Windows 11, плавная прокрутка и крупная сенсорная вёрстка
- Работает напрямую с Qualcomm QMI Voice и WMS (SMS) через локальный модемный драйвер
- Фоновый режим в области уведомлений: принимает звонки и SMS при закрытом окне
- Тональный набор DTMF во время вызова, переключение динамика, выключение микрофона
- Настраиваемые шаблоны быстрых SMS-ответов при отклонении звонка
- Интерфейс на русском и английском языках

## Скачать

Забирайте готовую сборку из [последнего релиза](../../releases/latest):

- **QmiPhone-arm64.zip** — Готовое приложение для устройств на Windows 11 ARM64 с модемом Qualcomm QMI

<details>
<summary><b>Сборка из исходников</b></summary>
<br>

Требуется .NET SDK с поддержкой Windows App SDK / WinUI 3:

```powershell
dotnet publish src/app/CerroPhone.csproj -c Release -r win-arm64 --self-contained true
```

</details>

## Частые вопросы

<details>
<summary><b>На каких устройствах работает QmiPhone?</b></summary>
<br>

На любом устройстве с Windows ARM64, где поднят интерфейс модема Qualcomm QMI (например, nubia Z60 Ultra с драйвером nxmss из основного проекта).

</details>

<details>
<summary><b>Нужен ли интернет для звонков и SMS?</b></summary>
<br>

Нет. Это обычная сотовая связь и SMS через SIM-карту и модем телефона — никаких сторонних серверов.

</details>

<details>
<summary><b>Где хранятся контакты, история и переписка?</b></summary>
<br>

Только локально в папке данных пользователя на устройстве. Приложение никуда ничего не отправляет.

</details>

---

Часть экосистемы [Windows 11 на nubia Z60 Ultra](https://github.com/param0/Nubia-Z60-Ultra-Windows), работает на любом устройстве Windows ARM64 с интерфейсом Qualcomm QMI.
