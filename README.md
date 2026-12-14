# zmk-split-battery-tray

GNOME Shell and Windows taskbar indicators that show the **left** and
**right** battery percentages of a [ZMK][zmk] split keyboard used in
dongle mode.

The dongle's stock USB-HID interface only carries keyboard reports, so
this project ships **two pieces** that work together:

1. A small **firmware patch** (under `firmware/`) you drop into your
   [`zmk-config`][zmk-config]. It adds a second USB HID interface on
   the dongle that publishes the peripheral battery values.
2. A host app that reads the battery interface. The **GNOME Shell
   extension** (under `extension/`) shows the values in the top bar.
   The **Windows app** (under `windows/`) shows them in the notification
   area.

[zmk]: https://zmk.dev
[zmk-config]: https://zmk.dev/docs/user-setup

## Screenshots

Stacked panel indicator (auto-hides when the dongle is unplugged):

![panel](docs/imgs/panel.png)

Click for a per-side breakdown with battery icons; the section header
reflects the device's USB iProduct name:

![menu](docs/imgs/menu.png)

## Compatibility

| Layer       | Compatibility                                                                                       |
| ----------- | --------------------------------------------------------------------------------------------------- |
| Firmware C  | Any ZMK split keyboard with a dongle (totem, corne, sofle, lily58, …). No board-specific code.      |
| USB VID:PID | Defaults to `1d50:615e` (OpenMoko's allocation for ZMK Project — shared by most ZMK dongle builds). |
| Host        | Ubuntu / GNOME Shell 45+. Tested on GNOME 46 / X11.                                                 |

If your dongle uses different USB IDs, override `VENDOR_ID` /
`PRODUCT_ID` in `extension/extension.js` and the `idVendor` /
`idProduct` in `udev/99-zmk-split-battery.rules`.

## Why

Out-of-the-box ZMK can publish per-side battery levels over BLE
(via the `ZMK_SPLIT_BLE_CENTRAL_BATTERY_LEVEL_PROXY` BAS proxy), but
that path is dead when the host talks to the dongle over USB. Existing
host-side tools like [`kot149/zmk-battery-center`][center] and
[`mh4x0f/zmkBATx`][batx] both assume a direct PC ↔ keyboard BLE link
and don't fit the dongle workflow. This repo fills that gap.

[center]: https://github.com/kot149/zmk-battery-center
[batx]: https://github.com/mh4x0f/zmkBATx

## Architecture

```
┌─────────────┐  BLE   ┌────────────┐  BLE   ┌─────────────┐
│  Left half  │ ─────► │   Dongle   │ ◄───── │  Right half │
│ (peripheral)│        │  (central) │        │ (peripheral)│
└─────────────┘        └─────┬──────┘        └─────────────┘
                             │ USB
                             │   ┌─ HID interface 1: keyboard (existing)
                             ├───┤
                             │   └─ HID interface 2: vendor battery (added)
                             ▼
                       ┌──────────┐
                       │  Linux   │  /dev/hidrawN  ──┐
                       │  kernel  │                  │
                       └──────────┘                  │
                                                     ▼
                                              ┌─────────────┐
                                              │ GNOME Shell │
                                              │  extension  │
                                              └─────────────┘
```

Report format and discovery logic live in [`DESIGN.md`](./DESIGN.md).

## Install

Clone this repo first — both steps below run from its root:

```sh
git clone https://github.com/bogamie/zmk-split-battery-tray.git
cd zmk-split-battery-tray
```

### Firmware patch

Drop the two files in `firmware/` into your shield directory inside
your `zmk-config` repo:

```
config/boards/shields/<your-shield>/
├── battery_hid.c          # the HID descriptor + listener
├── CMakeLists.txt         # gates battery_hid.c on a Kconfig flag
└── (existing .conf, .overlay, Kconfig.defconfig — see below)
```

Then add the Kconfig option in `Kconfig.defconfig` (inside the dongle's
`if SHIELD_<YOUR_DONGLE>` block):

```kconfig
config ZMK_SPLIT_BATTERY_HID_REPORT
    bool "Expose left/right peripheral battery levels via a custom USB HID report"
    default y
    depends on ZMK_USB && ZMK_SPLIT_BLE_CENTRAL_BATTERY_LEVEL_FETCHING
```

And in your dongle's `.conf`:

```conf
CONFIG_ZMK_SPLIT_BLE_CENTRAL_BATTERY_LEVEL_FETCHING=y
CONFIG_USB_HID_DEVICE_COUNT=2
```

Commit, push, let GitHub Actions build, flash dongle + halves.

### Extension

```sh
./install.sh
```

That installs the udev rule, compiles the GSettings schema, copies the
extension into
`~/.local/share/gnome-shell/extensions/zmk-split-battery@bogamie.github.io/`,
and enables it. Reload GNOME Shell:

- **X11**: press `Alt+F2`, type `r`, hit Enter.
- **Wayland**: log out and back in.

### Windows

Run `dist/windows/ZMK-Split-Battery-Tray-Setup-x64.exe` from this repository's
build output. The x64 installer includes the .NET Desktop Runtime and
installs for the current user. It adds **ZMK Split Battery Tray** to the
Start menu and offers a desktop shortcut.

The notification area icon shows left and right battery levels as two bars.
The bars round to the nearest 10%, with empty and full reserved for exactly
0% and 100%. A dash marks an unknown level. Hover over or click the icon to
see both exact percentages. Use its menu to swap left and right, toggle
**Start at sign-in**, or exit.
Windows may place the icon in the notification area's overflow menu.
To turn automatic startup off, click **Start at sign-in** again.
Use Windows **Installed apps** to uninstall. Exit the tray app first
when upgrading or uninstalling.

#### Build the Windows installer

On GitHub, open **Actions → Windows Installer → Run workflow**. You can
optionally set the installer version. Download
`ZMK-Split-Battery-Tray-Setup-x64.exe` from the run's **Artifacts** section.
The workflow also builds the installer when Windows files change on
`main`.

In Windows PowerShell at the repository root, with the .NET 10 SDK
and Inno Setup 6 installed:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\Build-Installer.ps1
```

#### Run from source

The console probe prints the connection state and battery reports from
the flashed dongle. Press Ctrl+C to close it, or launch the tray app
directly for development:

```powershell
dotnet run --project windows/BatteryProbe
dotnet run --project windows/BatteryTray
```

## Settings

The two flags users typically need are exposed through the standard
GNOME extension preferences UI. Open it from the Extensions app, or
run:

```sh
gnome-extensions prefs zmk-split-battery@bogamie.github.io
```

| Setting                  | Default | What it does                                                                                                |
| ------------------------ | ------- | ----------------------------------------------------------------------------------------------------------- |
| Swap left and right      | off     | Flip if your halves appear reversed. ZMK assigns peripheral slot indices in pairing order, not by position. |
| Hide when disconnected   | on      | Remove the panel indicator entirely while the keyboard is unplugged.                                        |

## Other tweaks (require code edit)

| Want to…                          | Where                                                                                |
| --------------------------------- | ------------------------------------------------------------------------------------ |
| Match a different USB VID/PID     | `extension/extension.js` (`VENDOR_ID` / `PRODUCT_ID`) and the udev rule              |
| Change the panel font size        | `extension/stylesheet.css` → `.split-battery-letter` / `.split-battery-pct` font-size |
| Change the menu device-name       | iProduct in firmware (`CONFIG_USB_DEVICE_PRODUCT`), or strip prefix in `extension.js` |
| Lower first-display latency       | `CONFIG_ZMK_BATTERY_REPORT_INTERVAL=30` in dongle `.conf`                            |

## Troubleshooting

| Symptom                                | Check                                                                                                |
| -------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| Extension loaded but no values         | `ls /dev/hidraw*` after flash — does a new node appear? `cat /sys/class/hidraw/<N>/device/uevent`.   |
| `Searching for dongle…` won't go away  | Wait up to 60 s after first plug — battery events fire at the ZMK report interval.                   |
| Permission denied on `/dev/hidraw*`    | Re-run `sudo udevadm control --reload-rules && sudo udevadm trigger`, then replug dongle.            |
| Shell logs                             | `journalctl --user -f /usr/bin/gnome-shell`                                                          |

## Acknowledgments

- [ZMK firmware][zmk] (MIT) — the underlying split keyboard stack and
  battery event API consumed by the firmware patch.
- [`kot149/zmk-battery-center`][center] and [`mh4x0f/zmkBATx`][batx] —
  prior-art for ZMK battery monitoring on the desktop, both BLE-based.
  This project takes the dongle-USB path that neither covers.

## License

[MIT](./LICENSE) — see file. The firmware patch consumes ZMK and
Zephyr APIs but contains no copied code; ZMK itself is MIT and Zephyr
is Apache-2.0, both compatible.
