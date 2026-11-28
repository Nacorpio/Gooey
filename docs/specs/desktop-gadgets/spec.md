# Desktop gadgets

Requested by the author on 2026-11-28: "I'd like to look at the possibility of adding a package that extends the framework with desktop gadgets." Feasibility was explored and the author answered its first questions; see Decisions. Working package name: `Gooey.Gadgets`.

## What a desktop gadget is here

A small, always-available piece of UI that lives on the desktop instead of in an app window, like the Windows Vista and 7 sidebar gadgets: a clock, a CPU or GPU meter, a chat unread counter, an Agent status panel, a stock ticker, a game server monitor. Gadgets are usually transparent or non-rectangular, sit on the desktop or float above other windows, and run all day.

## Ways to host gadgets on Windows

| Approach | How | Verdict |
| --- | --- | --- |
| **Borderless, transparent top-level windows** | One window per gadget, with a DirectComposition swap chain that has per-pixel alpha (`CreateSwapChainForComposition`, premultiplied alpha), placed at the bottom of the z-order or kept topmost, optionally click-through (`WS_EX_TRANSPARENT`) | **Feasible, documented, recommended.** Fits Gooey's own D3D12 renderer (ADR-0002) and custom Window Chrome (ADR-0015). |
| **Pinned behind the desktop icons** | Re-parent the window into Explorer's `WorkerW` window, as Wallpaper Engine and Lively Wallpaper do | Works today but **undocumented**; breaks when Explorer restarts and can change with any Windows update. Offer at most as an opt-in mode. |
| **Windows 11 Widgets board** | A packaged app (MSIX) registers a widget provider; the board renders Adaptive Cards JSON | **Not a fit for custom drawing**: the board draws the card, not Gooey. Could be an optional export target for simple data gadgets. |

## Why Gooey is a good base for gadgets

- **Idle costs nothing.** The On Demand Render Mode (ADR-0007) draws only when a value changes; a clock draws once per second or minute. Many gadgets running all day must not cost battery.
- **Small memory.** NativeAOT and data-oriented storage keep one host process small. All gadgets run as windows of **one host process**, not one process each.
- **Gadgets as data.** Under NativeAOT, code cannot be loaded at runtime (ADR-0006), but UI Documents (ADR-0013) and Themes (ADR-0014) can. A gadget can therefore be a UI Document plus a Theme, bound to data sources the host provides (time, system metrics, app Signals). Users install gadgets after the app ships, safely, and an LLM can generate a gadget from a description.
- **Compiled gadgets** for full power are normal Components inside the host app.

## Features to plan for

- Drag to position, snap to screen edges and to other gadgets, remember positions per monitor, and handle DPI and monitor changes (Desktop Integration spec).
- Modes: on the desktop (bottom), always on top, and click-through; a key binding to bring all gadgets to the front.
- Hide automatically when a fullscreen app or game runs, and during presentations.
- A gadget gallery Component to add, remove and configure gadgets, with a Property Grid for settings (developer-tools spec).
- Data sources as a registry: clock, CPU, GPU, memory, network, battery, weather and app Signals, each provided by the host or by an Extension.
- Commands and Agents: each gadget's actions are Commands, and an Agent can add or update a gadget.

## Risks

- `WorkerW` pinning is undocumented and fragile; keep it optional.
- Per-pixel transparent windows need DirectComposition, a second swap-chain path beside the window one. Moderate work.
- Third-party gadgets as UI Documents need a strict permission model for data sources (system metrics are harmless; app data and the network are not).
- Many top-level windows: hit testing, focus and Alt+Tab must be handled so gadgets never steal focus or appear in the task switcher (`WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`).

## Recommendation

Feasible. Build it as `Gooey.Gadgets` after the core framework, the D3D12 backend and UI Documents exist, with:

1. one host process with one DirectComposition window per gadget,
2. bottom, topmost and click-through modes, with `WorkerW` pinning only as an opt-in,
3. gadgets as UI Documents plus Themes with permissioned data sources, and compiled gadgets as normal Components,
4. a Scenario budget for 20 idle gadgets: 0 frames drawn while nothing changes, and memory comparable to one small app.

## Decisions (2026-11-28)

1. **Both audiences.** `Gooey.Gadgets` serves app developers, whose apps ship their own gadgets (a chat app's unread gadget), and end users, through a gadget host app built on Gooey where users install gadgets as UI Documents. The host is a separate app on top of the package, so the package itself stays a library.
2. **Windows only for now, cross-platform later.** Gadget hosting goes behind the platform interface of ADR-0016 from the start, so macOS desktop widgets and Linux can be added later without changing gadget code.
3. **Export to the Windows 11 Widgets board: yes.** A gadget whose UI Document uses only what Adaptive Cards can express can also be registered as a Widgets board widget. This needs a packaged app (MSIX) and a widget provider, and gadgets that use custom drawing cannot be exported; the gallery should show which gadgets can.

## Permission model for user-installed gadgets

**Decided on 2026-11-28 (decision 4): "declare, tier and manage".** The author chose this from three options:

1. *Declare and consent*: a manifest and one install-time consent screen. Too thin for gadgets from strangers.
2. ***Declare, tier and manage*: everything described in this section. Chosen for version 1.**
3. *OS-enforced sandbox*: option 2 plus a separate gadget host process in a Windows AppContainer, so Windows itself enforces network and file access. Deferred until third-party gadget distribution is real.

To keep option 3 possible later, data reaches gadgets only through **one narrow binding interface**, which a sandboxed host process can implement without changing any gadget. **Personal plus Outbound is forbidden by default**; a policy can allow it, and the consent screen then states plainly what data could leave the machine.

### How a gadget asks

1. **Declared in a manifest.** A gadget package is a UI Document, a Theme and a manifest. The manifest lists every data source the gadget binds to, with a scope and a reason in plain words. A binding to a source that is not declared fails when the gadget loads, so a gadget can never reach more than it asked for.

   ```json
   {
     "id": "com.example.unread",
     "version": "1.2.0",
     "permissions": [
       { "source": "system.clock" },
       { "source": "app.chat.unreadCount", "reason": "Shows how many messages are unread" },
       { "source": "network.http", "hosts": ["api.weather.example"], "reason": "Loads the forecast" }
     ]
   }
   ```

2. **Data Source Risk tiers**, like Command Risk (ADR-0010), declared by each data source's author:
   - **Public** (clock, date, time zone): granted without asking.
   - **System** (CPU, GPU, memory, battery, network speed): granted at install, listed on the consent screen.
   - **Personal** (app Signals such as messages, contacts, calendar, files): asked for one by one.
   - **Outbound** (network hosts, clipboard writes, invoking Commands): asked for per host or per Command.
   - **Combination rule**: a gadget that asks for Personal and Outbound sources together could send private data away, so the combination is forbidden by default. A policy can allow it, and the consent screen then says so plainly ("can send your unread messages to api.weather.example").
3. **Asked at install, and just in time for optional sources.** The install screen lists the required sources with their reasons and the descriptions from the data sources' XML documentation. Optional sources are asked for the first time the gadget uses them: the gadget shows a placeholder with an Allow button instead of a system dialog popping up by itself.
4. **Denial never breaks a gadget.** A denied binding resolves to an empty or placeholder value, and the gadget must render without it, the same rule as invalid Themes falling back to their base (ADR-0014).
5. **Actions keep their own checks.** A gadget that invokes Commands still goes through Command Risk confirmation (ADR-0008); a data permission never implies an action permission.
6. **Generated gadgets start with nothing.** A gadget written by an LLM or an Agent gets no grants beyond the Public tier until the user reviews and installs it.

### Where grants are stored

1. **Per user, per gadget identity**: keyed by gadget ID and publisher (a signature when the package is signed), in the host's local app data folder, for example `%LOCALAPPDATA%\<Host>\gadgets\grants.json`.
2. **Tamper-resistant**: the file carries an HMAC whose key is protected with DPAPI (`CryptProtectData`), so another program cannot quietly add grants by editing the file.
3. **Updates re-ask only for what is new**: when a new version declares more sources, only the added ones are asked for; removed ones are revoked automatically.
4. **Visible and revocable**: the gadget gallery has a Permissions page (built with the Property Grid) that lists each gadget's grants and when each source was last used, and `gadget.revoke` is a Command, so Agents and Key Bindings can use it too.
5. **First-party gadgets**: an app's own compiled gadgets that bind to that app's Signals are trusted by the app that ships them and need no prompt; the permission model applies to gadgets installed as data.
6. **Policy**: an administrator or an app can provide a policy file (or registry policy) with allowed and denied sources and publishers, which the host applies before asking the user.

## Tickets and what comes later (2026-11-28)

Ticketed under `issues/`: one compiled gadget on the desktop, many gadgets in one host process, modes, drag and snap, auto-hide, opt-in `WorkerW` pinning, the data source registry, grant storage, and the policy file. These do not need UI Documents.

Ticketed when UI Documents (`docs/specs/ui-documents/spec.md`, Stage 1), the `components` spec and the Property Grid exist. UI Documents bind through the same data source registry (ticket 07):

- Loading gadgets as data (UI Document, Theme and manifest), with undeclared bindings failing at load and denied bindings showing a placeholder.
- The consent screen and just-in-time Allow, with the Personal plus Outbound combination rule, and generated gadgets starting with Public grants only.
- The gadget gallery with its Permissions page and the `gadget.revoke` Command.
- Gadget actions as Commands, and Agents adding or updating gadgets.
- Export to the Windows 11 Widgets board.

## Open questions

- Who defines the Data Source Risk tier of a data source contributed by an Extension, and can an app raise it?
- Is the end-user gadget host part of this repository, or a separate product?
