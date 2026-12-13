# Veqlo Quick design system — Apple sheet (1.3)

Direction, in the owner's words: Apple style, no garish colours, no
gradients; more human, more normal, more simple. An iOS/macOS grouped
sheet (Settings, Preview, share sheet) translated to a Windows WPF
utility.

## Tokens

- Grouped background: `#F2F2F7` light, black dark.
- Inset groups: white light, `#1C1C1E` dark, 14px continuous corners,
  hairline separators inset 16px, no borders, no shadows on groups.
- Text: black/white primary, `rgba(60,60,67,.6)` secondary
  (`rgba(235,235,245,.6)` in dark).
- One sober accent: system blue `#007AFF` / `#0A84FF` — primary pill
  button, switch on-state, links, slider fill, focus. Nothing else
  is coloured except real success/warning/error states.
- Segmented control: grey fill track `rgba(118,118,128,.12)`, white
  selected pill (`#636366` dark) with a soft shadow, springs between
  segments.
- Switch: native 51×31, white knob with shadow, stretches while
  pressed, track cross-fades with the same spring.
- Buttons: pills, 44px. Primary blue, secondary grey fill, ghost
  blue text.
- Footer: liquid glass bar, approximated cheaply in WPF (below).
- Type: Segoe UI Variable on Windows (the native face), 28px bold
  title, 15px body, 13px uppercase section labels, tabular numbers.
- Motion (apple-design skill, Emil Kowalski, MIT): interruptible
  springs from the current value, press feedback on pointer-down,
  velocity handoff, reduced motion respected.

## Liquid glass, and what it costs

Owner's ask: liquid glass, but light on resources. WPF has no cheap
backdrop blur: `AllowsTransparency` + acrylic-style blur burns GPU
and kills ClearType text, and a `DropShadowEffect` blur re-renders
the whole subtree to an intermediate surface on every press/hover —
the old footer shadow (blur radius 28) was the most expensive thing
in the app. Real mica via DWM would be cheap, but it needs a
transparent window background, which loses ClearType and is mostly
covered by the opaque groups anyway.

So the glass is painted, not blurred (`LiquidGlassBorder` in
`WpfTheme.cs` and the installer): translucent fill
(alpha ~198 light / ~205 dark), a 1px bright specular line along the
top edge, a 1px glass edge, and a layered static shadow made of
three offset rounded rects with falling alpha. All plain geometry
in `OnRender`, shared theme brushes mutated in place on a Windows
light/dark flip. The primary pill button carries the same 1px
specular highlight. Cost: a handful of static shapes per repaint,
zero per-frame work, zero CPU at rest — springs only animate
transform/opacity and unsubscribe from `CompositionTarget.Rendering`
when they settle. The web prototype uses real `backdrop-filter`
(blur 18px + saturate) but only on the small floating surfaces
(action bar, nav, toast), never animated, with an opaque fallback
under `prefers-reduced-transparency`.

## Where this came from

Skills used for real, all MIT: apple-design and emil-design-eng
(Emil Kowalski), ui-ux-pro-max (nextlevelbuilder), frontend-design
(Anthropic), interface-polish, better-ui/layout/typography/motion
(jakubkrehel), web-design-guidelines (Vercel), break-ui. Earlier
monochrome rounds are kept in `docs/design-critique-v4.md` for the
record; the owner asked for real Apple style after seeing them, so
the neutral system palette above replaced flat black-and-white.

