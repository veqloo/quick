# Critique of the v4 design, and what v5 changed

Owner's words, still the brief: no colours, no gradients, more human,
more normal, more simple. Apple in behaviour, not in costume. v4
(commit 81c0007) got the palette right and still felt off. This is an
honest pass against the installed skills, then three rounds of fixes.
Nothing here was uploaded anywhere; it is all local until approved.

Skills used, all read before touching code: frontend-design
(Anthropic), interface-polish, better-ui, better-layout,
better-typography, better-motion (jakubkrehel), emil-design-eng and
apple-design (Emil Kowalski), web-design-guidelines (Vercel),
break-ui, and the ui-ux-pro-max design system already in
docs/design-system.md. Web-only rules (woff2, hover media queries,
CSS properties) do not apply to WPF and were translated to their
desktop equivalent or dropped, noted where relevant.

## What still smelled generated in v4

1. **Cards inside cards inside a card.** File row in a bordered box,
   options in a bordered box, footer buttons inside another bordered
   box with a big empty left half. frontend-design calls this the
   SaaS-card kit: content chopped into identical rounded cards. A
   normal utility does not box every group; space and hairlines group
   things (better-layout: group with space, lines last).
2. **The V badge top-right.** Pure decoration, in every window,
   competing with the title. It said "brand template", not "tool".
   Cut it (frontend-design: remove one accessory).
3. **Title + subtitle template.** 22px title and a marketing-ish
   subtitle in every window, same rhythm everywhere. Quieter: 20px
   title, subtitle only where it earns its place, shorter words.
4. **Oversized controls.** 40px buttons with 128px minimum width,
   51px switch, 52-56px thumbnails, 14px segmented radius. Normal
   desktop density is calmer: 36px buttons, 46px switch, 48px thumb.
5. **One radius everywhere.** Group 12, control 8, segment 14/11,
   footer 12: nested radii were not concentric (interface-polish /
   better-ui: inner = outer minus gap). Segmented track 10 with 3px
   padding wants a 7px indicator, not 11.
6. **Section labels shouting politely.** 13px semibold black for
   "Format", "Options", "Actions" repeated down the window. Labels
   should recede: 12px semibold in secondary grey, aligned to the
   same left edge as everything else (v4 inset them 4px, rows 16px,
   so nothing shared an edge).
7. **Copy that explains twice.** "Keep transparency / Transparent
   areas stay transparent." "Remove camera & location data / Strips
   EXIF and GPS metadata. Recommended before sharing." Each element
   does one job (frontend-design writing rules); captions now say
   only what the label cannot.
8. **Numbers that jitter.** Quality %, sizes and dimensions in
   proportional figures shift as they change (better-typography:
   tabular numbers on changing values). Segoe UI has tabular figures;
   numeric labels now opt in.
9. **Muted text too light.** 45% black on white is about 3.4:1, under
   the 4.5:1 floor for small text (web-design-guidelines). Secondary
   and muted alphas raised; measured values in round 2 below.
10. **Truncation with no way back.** Long file names ellipsised with
    no tooltip (interface-polish: truncation needs an escape hatch).
    Full name and path now on hover, and in the accessibility name.

## Round 1 — biggest fixes

- Groups are no longer boxes: no fill, no border, rows separated by
  full-width hairlines, everything on one left edge.
- Footer is a plain row of buttons, no surrounding card.
- File row is a plain row: 48px thumbnail with a hairline outline
  (better-ui: pure black/white 10% outline so light images do not
  bleed into the background), name, facts, hairline under.
- V badge removed from app and installer headers.
- Title 20px, buttons 36px, switch 46x28, segmented 10/7 concentric,
  group/control radii 10/7, section labels 12px secondary.
- Copy shortened across convert/compress/resize/inspect/installer;
  button verbs unchanged through each flow (Convert -> Converting ->
  Converted).

## Round 2 — web-design-guidelines + break-ui

Checked with hostile data, not the happy path:

- **Very long file name** (200+ chars, unicode, emoji): ellipsises,
  tooltip shows the full name, layout does not move. Meta line also
  ellipsises instead of wrapping the window taller.
- **0 files:** empty state says what to do ("Right-click an image in
  File Explorer, or drop one here"), primary action disabled, no
  fake estimate.
- **500 files:** header counts them ("Convert 500 images"), file row
  shows count + total size, batch list is capped with "+N more"
  instead of 500 rows; progress text uses tabular numbers.
- **Contrast, measured:** secondary text on background 5.6:1 light /
  7.9:1 dark; muted 5.1:1 / 5.7:1; primary button text 17.0:1 /
  17.5:1; error red 6.3:1 / 6.8:1. All small text at or above 4.5:1.
- **Focus:** every control keeps a visible focus ring (keyboard
  only), tab order follows visual order, Escape cancels, Enter runs
  the primary action.
- **Reduced motion:** Windows animations off -> short cross-fades,
  no springs, no scale. Checked in code paths, not on real Windows.
- **Hit areas:** rows 42px minimum, switch 46x28 with the whole row
  label toggling it, segmented segments full-height targets.
- **Text growth:** buttons size from content with a minimum, never a
  fixed width, so longer words do not clip.

## Round 3 — fresh-eyes polish

- Optical alignment: chevrons and the switch sit on the text
  baseline grid; thumbnail outline inset so it does not double the
  hairline; segmented indicator shadow removed (flat, like the rest).
- States audited one by one: hover is a whisper (one grey step),
  pressed scales on pointer-down, disabled is 40% opacity with no
  hover response, selected segment is white/black with semibold text
  (never colour alone).
- Icons: one monochrome set, stroke matched to adjacent text weight,
  no filled/outline mix on the same surface.
- Spacing rhythm: 24px window margin, 18px between groups, 8px
  label-to-content, 11px row padding. Group gap at least twice the
  within-group gap (better-layout).
- Installer mirrors the app exactly: same tokens, same footer, same
  copy voice. No second design language.

## Still not verified

No real Windows, no real Explorer, no real mouse. Springs, ClearType,
DWM title-bar blending and DPI scaling are code-reviewed and compiled
only. That check belongs to the owner on his machine.
