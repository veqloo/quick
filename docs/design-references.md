# Design references — Veqlo Quick 1.3

Why this file exists: the 1.2 interface worked but looked like a generic
card dashboard. For 1.3 we researched the design-reference sites built
for AI agents, plus Apple's Human Interface Guidelines, and rebuilt the
interface from those patterns. Patterns only — no copied screens, no
Apple assets, everything drawn in code with Segoe UI Variable.

## What we could and could not access (honest status, Dec 2026)

| Site | What it offers | Access |
| --- | --- | --- |
| [Mobbin](https://mobbin.com/mcp) | Huge library of real app screens/flows; MCP for agents | MCP is in paid plans only; no screens consulted without an account. Public [llms.txt](https://mobbin.com/llms.txt) describes the agent flow. |
| [Refero](https://refero.design) | Screens, flows, patterns; Refero Styles publishes design tokens | Full library + MCP are paid; homepage/categories and some Styles pages are public. |
| [21st.dev](https://21st.dev) | Copyable React/Tailwind components + agent prompts | Limited free prompts per day. Web components, not native desktop patterns — inspiration only. |
| [Transitions.dev](https://transitions.dev) | UI transition patterns for agents (modal, success, error, toggle…) | Public demos; some Pro content. Used for success/error state thinking. |
| [Beautiful UI](https://beautifului.dev) | Polished primitives, task/status rows | Public demos. Its task-row idea informed the result list. |
| [Mozaika](https://mozaika.design/compare/agent-readiness) | Measured web references exported as tokens | Small free MCP tier claimed on its own comparison page (interested source). |
| [Lazyweb](https://design.lazyweb.com/compare/lazyweb-vs-pageflows-vs-screenlane) | Real screens/flows + MCP | Claims free MCP; not tested with an account here. Growth/onboarding focus. |
| [Nicelydone](https://nicelydone.club/pricing?reason=premium) | SaaS screens/flows/components + MCP | Very limited free previews; library + MCP paid. |
| Page Flows / Screenlane | Recorded flows | Paid, no public MCP; Screenlane merged into Page Flows in 2024. |
| [Apple HIG](https://developer.apple.com/design/human-interface-guidelines) | Official guidance: materials, layout, color, typography, buttons, sheets | Fully public. This is the normative source for 1.3. |
| [Microsoft DWM backdrop](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwm_systembackdrop_type) | Mica/Acrylic for Win32 windows | Public docs. See the Mica decision below. |

Conclusion: paying for Mobbin/Refero just for this redesign was not
worth it — their libraries are mostly mobile/web and an agent mostly
receives reference images. The useful free combination was Apple HIG
for structure and materials, Transitions.dev/Beautiful UI for states,
and Refero Styles for how a system is expressed as tokens.

## Diagnosis of 1.2

The values were Apple, the composition was not. The palette copied iOS
system colors, but they were applied like a web SaaS component kit:
bordered, shadowed cards for everything, a tinted icon disc in every
header, six competing format cards, two spec cards side by side, and a
flat button row. Nothing was grouped the way Settings groups things,
so every element shouted at the same volume.

## Patterns adopted in 1.3

- **Grouped inset lists** (HIG layout/materials): grouped background
  (`#F2F2F7` light, black dark), flat white/`#1C1C1E` groups with
  radius 12, no borders, no shadows on content. Rows inset 16px,
  hairline separators inset 16px from the left, never after the last
  row. Uppercase 11px section headers aligned with row text, and
  section footers that explain consequences.
- **Two layers** (HIG materials / Liquid Glass guidance): the content
  layer stays quiet and opaque; only the control layer floats. Here
  that is the floating capsule action bar at the bottom of every
  window — the one element with a shadow.
- **One accent, used with meaning** (HIG color): Veqlo violet
  `#6C4EFF` for the primary action, selection and sliders; green only
  for switches and success, red only for destructive/error. In dark
  mode, violet text/icons lighten to `#8B73FF` while filled buttons
  keep `#6C4EFF` so white text keeps its contrast.
- **Segmented control for formats**: all six formats visible in one
  control (radius 12 track, radius 9 selected segment), with the
  consequence of the choice explained in the section footer —
  instead of six cards competing for attention.
- **Label/value rows** for Inspect: label left, value right in
  secondary color, stacked sections instead of two columns. Actions
  (Privacy Clean, Copy Specs, Copy Image) are a grouped action list
  with chevrons, like Settings.
- **iOS-metric switches** (51×31, green), circular checkboxes,
  capsule primary button (40px), quiet filled secondary button,
  ghost text actions. Visible keyboard focus everywhere.
- **Typography hierarchy**: 21px semibold title, 13px secondary
  subtitle, 14px rows, 12px captions/footers, 11px section headers.
  Segoe UI Variable throughout.
- **States**: determined progress with real counts, success check in a
  tinted disc with a useful summary, errors with a concrete cause and
  a way back (patterns checked against Transitions.dev's public
  success/error references; no fake progress, no confetti).
- **Installer as one calm sheet**: same tokens, grouped location and
  menu options, one primary action — not a wizard.

## Decisions and non-decisions

- **No Mica backdrop (yet).** Mica needs a transparent WPF background
  plus frame extension, which breaks ClearType text rendering and
  cannot be verified without a real Windows 11 machine. Instead the
  title bar is tinted to the grouped background via
  `DWMWA_CAPTION_COLOR` (silently ignored on Windows 10), so the
  window reads as one surface. Revisit Mica once it can be tested on
  real hardware.
- **No motion system.** Dialogs open instantly; the only feedback is
  state change. If animation is added later, keep it to the
  150–220ms ease-out range and respect reduced-motion settings.
- **Violet, not Apple blue.** The accent is Veqlo's brand color, so
  the app reads as Veqlo first and Apple-inspired second.

## Tokens (as implemented in `src/app/WpfTheme.cs`)

| Token | Light | Dark |
| --- | --- | --- |
| Grouped background | `#F2F2F7` | `#000000` |
| Group surface | `#FFFFFF` | `#1C1C1E` |
| Row hover | `#F9F9FB` | `#2C2C2E` |
| Label primary | `#1C1C1E` | `#FFFFFF` |
| Label secondary | rgba(60,60,67,.60) | rgba(235,235,245,.60) |
| Separator | rgba(60,60,67,.29) | rgba(84,84,88,.47) |
| Fill (segmented/fields) | `#E9E9EB` | `#2C2C2E` |
| Accent (text/icon) | `#6C4EFF` | `#8B73FF` |
| Accent fill (buttons) | `#6C4EFF` | `#6C4EFF` |
| Success / switch on | `#34C759` | `#30D158` |
| Warning | `#FF9500` | `#FF9F0A` |
| Destructive | `#FF3B30` | `#FF453A` |

Radii: group 12, control 10, segment 9, floating bar 24, buttons
capsule. Spacing: 24 window inset, 20 between sections, 16 row inset.
Windows: 480px (Convert/Compress/Resize), 520px (Inspect, installer).


## apple-design skill (1.3 motion pass)

The 1.3 redesign follows the `apple-design` skill by Emil Kowalski
(MIT, https://aiforui.dev/skills/apple-design), distilled from Apple's
WWDC design talks: response on pointer-down, interruptible springs
(damping/response), velocity handoff, translucent materials and depth,
size-specific typography, reduced motion. See
`docs/apple-design-review.md` for the section-by-section review.
