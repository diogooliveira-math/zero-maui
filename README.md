# Zero

A minimal, offline-first Android shopping list app — and the complete development
environment to build it.

Everything you need lives in this folder:
- The app source code
- The Neovim editor config
- The Pi AI context (system prompt, templates, skills)
- An F# numerical scratchpad for algorithm work

---

## What Zero does

- Add items to a shopping list
- Tap a row to mark it purchased (strikethrough)
- Tap ✕ to remove an item
- Tap "Clear done" to batch-remove all purchased items
- Data persists locally — no internet, no accounts, no cloud

---

## First-time setup

### 1 — Install the .NET SDK and MAUI workload

```bash
# Install .NET (LTS) — safe to re-run, never downgrades
curl -fsSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel LTS --install-dir ~/.dotnet
export PATH="$HOME/.dotnet:$PATH"   # add to your shell profile

# Add the Android build workload
dotnet workload install maui-android
dotnet workload list    # must show maui-android
```

### 2 — Install the Neovim editor config

```bash
# Back up any existing config first if needed
mv ~/.config/nvim ~/.config/nvim.bak   # optional

# Install from this project
cp -r ~/Zero/nvim ~/.config/nvim

# Open Neovim — lazy.nvim auto-installs all plugins on first launch
nvim

# After plugins install, confirm servers are available:
:Mason    # omnisharp ✓   coreclr ✓
```

### 3 — Install the Pi CLI and API key

```bash
npm install -g @mariozechner/pi-coding-agent
pi --version    # confirm install

# Add to your shell profile (~/.bashrc or ~/.zshrc):
export OPENROUTER_API_KEY="sk-or-v1-..."
```

Verify everything works:

```bash
cd ~/Zero
nvim .
# Inside Neovim:
:LspInfo       # → omnisharp must be attached to .cs files
:PiAsk Hello   # → response must appear in a split
```

### 4 — (Optional) Install the F# numerical environment

```bash
cd ~/Zero/tools/fsharp
dotnet restore
dotnet fsi scripts/test.fsx   # must print: Inverse matrix: ...
```

---

## Project layout

```
Zero/
├── AGENTS.md               ← Pi agent: authoritative project instructions
├── CHEATSHEET.md           ← all keybindings and commands on one page
├── WORKFLOW.md             ← how to use Pi effectively (read this)
├── README.md               ← this file
│
├── .pi/                    ← Pi context for C# MAUI work
│   ├── SYSTEM.md           ← system prompt loaded on every session
│   ├── APPEND_SYSTEM.md    ← TDD enforcement appended to system prompt
│   ├── prompts/            ← /explain  /refactor  /review  /test
│   └── skills/
│       ├── android-lifecycle/SKILL.md
│       ├── async-threading/SKILL.md
│       └── maui-shopping-crud/SKILL.md + references/
│
├── nvim/                   ← Neovim config (copy once to ~/.config/nvim)
│   ├── init.lua
│   └── lua/
│       ├── options.lua     ← vim.opt settings
│       ├── plugins.lua     ← lazy.nvim, OmniSharp, nvim-dap, pi.nvim
│       ├── lsp.lua         ← OmniSharp + completion wiring
│       ├── dap.lua         ← netcoredbg + DAP keymaps
│       └── ai/pi.lua       ← pi.nvim keymaps
│
├── Zero.Domain/            ← net9.0  entities (ShoppingItem)
├── Zero.Application/       ← net9.0  interfaces (IShoppingRepository, IUiDispatcher)
├── Zero.Infrastructure/    ← net9.0  JsonShoppingRepository (file-based JSON)
├── Zero.Presentation/      ← net9.0  MainViewModel — testable without Android
├── Zero.Mobile/            ← net9.0-android  MAUI host, Views, DI root
├── Zero.Tests/             ← net9.0  42 tests, runs headlessly
└── Zero.sln
│
└── tools/
    └── fsharp/             ← F# + Math.NET numerical scratchpad
        ├── AGENTS.md       ← F# Pi context (active when cwd = tools/fsharp)
        ├── .pi/            ← F# system prompt, skills, prompts
        ├── scripts/
        │   ├── load-mathnet.fsx
        │   └── test.fsx
        └── FSharpEnv.fsproj
```

### Architecture: why ViewModels are a separate project

`Zero.Presentation` targets `net9.0` — not `net9.0-android`. This means
`Zero.Tests` (also `net9.0`) can reference and test ViewModels with
`dotnet test` on any desktop, without an Android runtime or emulator.

---

## Daily development workflow

```bash
cd ~/Zero
nvim .
```

```
🟥 Write a failing test  →  dotnet test Zero.Tests/  (Red)
🟩 Write minimum code    →  dotnet test Zero.Tests/  (Green)
🔁 Refactor              →  dotnet test Zero.Tests/  (still Green)
```

No production code exists in this project without a test covering it.

---

## Running the tests

```bash
# All unit tests — no device needed
dotnet test Zero.Tests/Zero.Tests.csproj

# Unit tests only (skip integration)
dotnet test --filter "Category!=Integration"

# With coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage
```

Current coverage: 42 tests across Domain, Infrastructure, and Presentation.

---

## Building and deploying the Android app

### Prerequisites

| Tool | Check |
|------|-------|
| .NET SDK ≥ 9 | `dotnet --version` |
| MAUI Android workload | `dotnet workload list` |
| Android SDK | `echo $ANDROID_HOME` |
| Java JDK ≥ 17 | `java -version` |
| adb | `adb version` |

### Enable USB debugging on your phone

`Settings → About phone → tap Build number 7 times → Developer options → USB debugging ON`

### Build and install

```bash
# Build the debug APK
dotnet build Zero.Mobile/Zero.Mobile.csproj -f net9.0-android

# Confirm your device is connected
adb devices

# Install
adb install Zero.Mobile/bin/Debug/net9.0-android/com.zero.app-Signed.apk

# Watch logs
adb logcat -s "Zero" "*:E"
```

### Publish a release APK

```bash
dotnet publish Zero.Mobile/Zero.Mobile.csproj -f net9.0-android -c Release

# APK location:
# Zero.Mobile/bin/Release/net9.0-android/publish/com.zero.app-Signed.apk
```

---

## Where data is stored

```
/data/data/com.zero.app/files/zero_list.json
```

Private to the app. No permissions needed. Survives updates; deleted on uninstall.

```bash
# Inspect on device
adb shell run-as com.zero.app cat files/zero_list.json

# Reset
adb shell run-as com.zero.app rm files/zero_list.json
```

---

## Using Pi (AI assistant)

Open from the project root so Pi finds `.pi/` and `AGENTS.md`:

```bash
cd ~/Zero && nvim .
```

| Key | Mode | Action |
|-----|------|--------|
| `<leader>ai` | Normal | Ask Pi — current buffer as context |
| `<leader>ai` | Visual | Ask Pi — selection only (preferred) |
| `<leader>al` | Normal | Open session log |

Quick examples:

```
/review thread-safety             ← review a method for threading issues
/skill:async-threading            ← load threading domain knowledge first
/skill:android-lifecycle          ← load lifecycle patterns
/test CancellationToken edge case ← generate a targeted test
```

See `WORKFLOW.md` for the full decision guide on when and how to use Pi.

---

## F# numerical scratchpad

For algorithm prototyping and numerical validation before porting to C#:

```bash
cd ~/Zero/tools/fsharp
dotnet fsi scripts/test.fsx           # run example (matrix inversion)
dotnet fsi                             # open REPL

# Inside REPL:
#load "scripts/load-mathnet.fsx";;
```

When you open Neovim from `tools/fsharp/`, Pi automatically switches to the
F# context (different `AGENTS.md` + `.pi/`):

```bash
cd ~/Zero/tools/fsharp && nvim .

# F# Pi skills available:
/skill:fsharp-interactive
/skill:mathnet-linear-algebra
/skill:fsharp-numerics-patterns
```

---

## Extending Zero

### Add a feature (TDD)

1. Write a failing test in `Zero.Tests/`.
2. `dotnet test` → must fail (Red).
3. Implement minimum code.
4. `dotnet test` → must pass (Green).
5. Refactor → `dotnet test` → still Green.

### Add a repository method

1. Add to `IShoppingRepository` in `Zero.Application`.
2. Write a test in `Zero.Tests/Infrastructure/`.
3. Implement in `JsonShoppingRepository` in `Zero.Infrastructure`.

### Add a ViewModel command

1. Write a test in `Zero.Tests/Presentation/`.
2. Add `[RelayCommand]` method in `MainViewModel` (`Zero.Presentation`).
3. Bind in `MainPage.xaml` (`Zero.Mobile`).

### Add a new page

1. Create ViewModel in `Zero.Presentation/ViewModels/` (targets `net9.0`).
2. Write ViewModel tests in `Zero.Tests/Presentation/`.
3. Create View in `Zero.Mobile/Views/`.
4. Register in `MauiProgram.cs`.
5. Register Shell route in `App.xaml.cs`.

### Add a Neovim plugin

Edit `nvim/lua/plugins.lua`. Re-run `:Lazy sync`.

### Add a Pi prompt template

Drop a `.md` file in `.pi/prompts/`. Invoke with `/filename` in Pi's editor.
