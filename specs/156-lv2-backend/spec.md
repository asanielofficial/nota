<!-- SPDX-License-Identifier: AGPL-3.0-only -->
<!-- Copyright (c) 2026 Nota DAW Team and contributors. See AUTHORS and LICENSES/. -->

# Feature specification — Host LV2 plug-ins (Linux)

**Issue** [#74](https://github.com/nota-daw/nota/issues/74) · **Branch** develop · **Created** 2026-12-28 · **Status** Proposed

## Nota context

Add an LV2 backend for locally installed instruments and effects, independent of JUCE, following the
CLAP backend (specs/155-clap-backend). Settings, browser, device cards, the editor button and automation
lanes consume the new format. No new Nota control is proposed, so there is no mockup.

## User scenarios

1. **P1 — Find and play.** After a scan, installed LV2 instruments and effects appear once each, marked
   LV2, and play live and in export. A broken bundle does not stop the scan.
2. **P1 — Keep a session.** Saved parameters, plug-in state and automation return after reload,
   duplication and track off/on. A missing plug-in follows the existing missing-device behaviour.
3. **P2 — Own editor.** X11 UIs open embedded. Other plug-ins use the existing parameter controls.

## Requirements

- **FR-01** Search LV2_PATH when set, otherwise `~/.lv2`, `/usr/local/lib/lv2`, `/usr/lib/lv2` and the
  distribution's multiarch folder, plus user folders. Honour removed and restored defaults.
- **FR-02** Identify a plug-in by its URI. Scan in `nota-scanworker`. Exclude only the plug-ins that
  require a feature Nota does not provide.
- **FR-03** Support mono/stereo audio, MIDI through atom ports, transport position, latency reporting,
  the worker extension and bounded block lengths.
- **FR-04** Address parameters by port symbol. Save and restore through the LV2 State extension.
- **FR-05** Offer LV2 on Linux only. Projects using it open elsewhere with the plug-in reported missing.
- **FR-06** No allocation, locking, logging or file access on the audio thread.

## Success criteria

- Two scans of a test bundle give the same two products and no app exit with a broken neighbour.
- A test effect renders identically before and after save, rescan and reload.
- Ten editor open/close cycles leave no orphan window.
- Existing format regression suites and performance limits still pass.

## Out of scope

Windows, macOS, GTK and Qt UIs, CV routing, presets browsing, MIDI-only processors and Downloads distribution.

## Assumptions

- File paths inside plug-in state are stored as given; moving referenced samples is not handled.
- Additional audio buses are silent or discarded.
