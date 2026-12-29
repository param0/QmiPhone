<a href="https://param0.github.io/QmiPhone/?lang=en"><img src="docs/img/keypad-en.webp" width="100%" alt="QmiPhone: calls and SMS on Windows"></a>

# QmiPhone

A native WinUI 3 Phone and SMS dialer for Windows devices with a Qualcomm QMI cellular modem: keypad, voice calls, SMS conversations, contacts and background tray mode.

**[Download](../../releases/latest)** &nbsp;·&nbsp; **[Try it in your browser](https://param0.github.io/QmiPhone/?lang=en#try)** &nbsp;·&nbsp; [Project page](https://param0.github.io/QmiPhone/?lang=en) &nbsp;·&nbsp; [По-русски](README.ru.md)

## Why it exists

### Real calls straight through the modem

When a call arrives, QmiPhone wakes from the tray, turns on the screen, shows a clean caller card and lets you answer, decline or send a quick SMS reply in one tap. During a call you have mute, speakerphone, volume control and a DTMF keypad for voice menus.

### SMS threads and local contacts

Messages are grouped into regular conversation threads, arrive even when the window is closed, and stay stored locally. Contacts live right in the app so names show up automatically in call history, chats and incoming call cards.

### Plays nicely with games and full-screen apps

When paired with WinBar from WinDeck, incoming calls and SMS appear as a compact top banner over games without kicking you to the desktop. Otherwise it sits quietly in the tray and looks like a built-in Windows 11 WinUI 3 app.

## Interface

<p>
<img src="docs/img/incoming-en.webp" width="49.4%" alt="Incoming call">
<img src="docs/img/talk-en.webp" width="49.4%" alt="Active call">
</p>
<p>
<img src="docs/img/chat-en.webp" width="49.4%" alt="SMS thread">
<img src="docs/img/recents-en.webp" width="49.4%" alt="Recent calls">
</p>
<p>
<img src="docs/img/contacts-en.webp" width="49.4%" alt="Contacts">
<img src="docs/img/settings-en.webp" width="49.4%" alt="Settings">
</p>

On the [project page](https://param0.github.io/QmiPhone/?lang=en#try) you can try an interactive copy right in your browser without downloading anything.

## Details

- WinUI 3 / Windows App SDK interface: native Windows 11 dark theme, touch-friendly controls
- Talks directly to Qualcomm QMI Voice and WMS (SMS) through the local modem driver
- Background tray mode: receives calls and messages even when the main window is closed
- In-call DTMF keypad, speakerphone toggle and microphone mute
- Editable quick-reply SMS templates when declining a call
- Russian and English interface

## Download

Grab the ready-made build from the [latest release](../../releases/latest):

- **QmiPhone-arm64.zip** — Ready-to-run app for Windows 11 ARM64 devices with a Qualcomm QMI modem

<details>
<summary><b>Build from source</b></summary>
<br>

Requires the .NET SDK with Windows App SDK / WinUI 3 support:

```powershell
dotnet publish src/app/CerroPhone.csproj -c Release -r win-arm64 --self-contained true
```

</details>

## Questions

<details>
<summary><b>Which devices does QmiPhone work on?</b></summary>
<br>

Any Windows ARM64 device exposing a Qualcomm QMI modem interface (such as the nubia Z60 Ultra with the nxmss driver from the main project).

</details>

<details>
<summary><b>Does it need internet for calls and SMS?</b></summary>
<br>

No. Calls and SMS go directly over your SIM card and the cellular modem, with no third-party servers.

</details>

<details>
<summary><b>Where are contacts, call history and messages stored?</b></summary>
<br>

Strictly locally in your user data folder on the device. Nothing is sent anywhere.

</details>

---

Part of the [Windows 11 on nubia Z60 Ultra](https://github.com/param0/Nubia-Z60-Ultra-Windows) ecosystem, works on any Windows ARM64 device exposing a Qualcomm QMI modem interface.
