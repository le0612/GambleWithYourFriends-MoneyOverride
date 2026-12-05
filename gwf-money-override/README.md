# GWF Money Override

A small [BepInEx 5](https://github.com/BepInEx/BepInEx) plugin that lets you set your
balance in **Gamble With Your Friends** (Steam appid 3892270) to any value you want,
by editing a plain text file — no memory scanning, no restarting the game to change it.

> Tested against game version **1.0.33** (Unity 6000.3.6f1, Mono build).

---

## 中文速览

给《朋友，梭哈吧》（Gamble With Your Friends）用的 BepInEx 5 插件：
改 `BepInEx/plugins/money_target.txt` 里的数字，游戏里余额就按这个数走；写 `0` 关闭；游戏里按 **F9** 一键开关。

- 先装 BepInEx 5 x64，再把 `GwfMoneyOverride.dll` 丢进 `BepInEx/plugins/`
- 改完文件**不用重启游戏**，一秒内生效
- 界面是事件驱动的：改完随便花一笔钱，右上角数字才会刷新
- 只适合单机或**所有在场朋友都同意**的私人房间

编译（不需要 .NET SDK）：`.\build.ps1 -GameDir "<游戏目录>"`

---

## Why this exists

The game stores the balance as a `BigNumber` (a `double` mantissa plus a `long` exponent)
inside a Mirror `SyncVar`. Because the host is the server, the host's value is authoritative.
This plugin simply writes that value and lets the game replicate it.

Note: the on-screen counter is **event driven**. After changing the value in memory, the HUD
only refreshes once the game processes a real money change — just spend or receive a tiny
amount (e.g. bet $1) and the number updates.

---

## Requirements

- Game: Gamble With Your Friends (Mono build — the folder has `MonoBleedingEdge` and
  `*_Data/Managed/Assembly-CSharp.dll`, **not** `GameAssembly.dll`).
- BepInEx 5.4.x **x64** for Windows.
- To build: .NET Framework `csc.exe` **or** the .NET SDK.

---

## Install

1. Install BepInEx 5 into the game folder
   (extract so that `winhttp.dll`, `doorstop_config.ini` and `BepInEx/` sit next to the game exe).
2. Build the plugin (see below) and copy `GwfMoneyOverride.dll` into `BepInEx/plugins/`.
3. Create `BepInEx/plugins/money_target.txt` containing the amount you want, e.g.:

   ```
   1500
   ```

4. Launch the game and join a lobby. Logs: `BepInEx/LogOutput.log`.

---

## Usage

| Action | Result |
| --- | --- |
| `money_target.txt` = a number | The plugin keeps the balance at that value |
| `money_target.txt` = `0` or `off` | Plugin does nothing |
| Press **F9** in game | Toggle between off and 1,000,000 |
| Any in-game bet/spend | Refreshes the HUD counter |

Edits to `money_target.txt` are picked up within about a second — no game restart needed.

---

## Build

### Option A — `csc.exe` (no SDK required)

Unity's managed assemblies target .NET Standard 2.1, so reference the game's own
framework assemblies and pass `/nostdlib+`:

```powershell
$game    = "C:\Path\To\Gamble With Your Friends"
$managed = Join-Path $game 'Gamble With Your Friends_Data\Managed'
$core    = Join-Path $game 'BepInEx\core'

& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' `
  /target:library /out:GwfMoneyOverride.dll /nologo /nostdlib+ /nowarn:0618 `
  /r:"$managed\netstandard.dll" `
  /r:"$managed\mscorlib.dll" `
  /r:"$managed\System.Runtime.dll" `
  /r:"$managed\UnityEngine.CoreModule.dll" `
  /r:"$managed\UnityEngine.InputLegacyModule.dll" `
  /r:"$managed\UnityEngine.dll" `
  /r:"$core\BepInEx.dll" `
  src\MoneyOverridePlugin.cs
```

`build.ps1 -GameDir "<path>"` does exactly this.

### Option B — .NET SDK

```powershell
dotnet build -c Release
```

(Or drop the source into any BepInEx 5 plugin template — only `BepInEx.dll`,
`UnityEngine.CoreModule.dll` and `UnityEngine.InputLegacyModule.dll` are needed.)

---

## How it works

- Finds the `MoneyManager` type at runtime (it lives in `Assembly-CSharp`).
- Copies the value into the `Network_balanceM` / `Network_balanceE` SyncVar properties.
- Everything is done via reflection, so the plugin does not need to be recompiled
  for small game updates that keep those field names.

The number is stored as `mantissa × 10^exponent`, so very large values are fine
(the suffix table in game covers up to `Ce` ≈ 10^63; beyond that the UI falls back
to scientific notation).

---

## Disclaimer

- Intended for **single-player and private lobbies where everyone present agrees**.
- Do not use it to gain an advantage over players who have not agreed, and do not use it
  in any competitive or public multiplayer setting.
- Not affiliated with the game's developer or publisher.
- Game updates may break this at any time. Use at your own risk.

MIT licensed.
