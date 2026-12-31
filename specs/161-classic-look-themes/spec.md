# Feature Specification: Bevel, Gel and Glass themes

**Created**: 2026-12-30
**Status**: Implemented, not yet seen running
**Mockup**: [`mockup.html`](mockup.html) — the six themes, with hover, menu and Settings states

## User scenarios

A user opens Preferences → Appearance, picks one of Bevel, Gel or Glass (light or dark), and
the whole window changes at once: buttons, fields, grooves, corners, device title bars and
the accent. Picking any earlier theme restores exactly what it looked like before.

## Requirements

- **FR-001** Six built-in themes: Bevel, Gel and Glass, each light and dark, in
  Classic-Look's default colour. They work with Follow system and the accent picker.
- **FR-002** Bevel: square corners and two 1 px rings, raised for buttons and cards, sunken
  for fields, grooves and pressed or checked buttons. No hover glow.
- **FR-003** Gel and Glass: 3 px corners; gradient (Gel) or half-gloss (Glass) buttons with
  a thin outline and a hover glow.
- **FR-004** Device title bars use the style's title gradient and title ink.
- **FR-005** The accent is the style's selection colour.
- **FR-006** Every new theme passes the existing readability and accent checks.
- **FR-007** The four existing themes are unchanged.

## Out of scope

Classic-Look's other six colours. An upstream pull request. Compared with the mockup, the
first version leaves out the gloss on title bars, gradient knob caps, the accent line on
tabs, gradient list rows and the highlight across the window face.

## Success criteria

- All theme checks pass; the app builds on the three platforms in CI.
