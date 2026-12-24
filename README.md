# Sprout

> Status: just started. This README sets out the design the app inherits; the
> sections below it are placeholders to fill in as the project takes shape.

Sprout uses the same visual design as [todo-app](https://github.com/fhazdev/todo-app):
the **Organic** design system. The app is mobile-first, laid out for a 412 × 892
Android viewport, and sits in a centred column of that width on a desktop browser.

---

## Design

Everything the design needs is in [`design/`](design/):

| File | What it is |
|---|---|
| `design/organic-system.css` | The Organic design system stylesheet, the source of truth for tokens |
| `design/tailwind-theme.css` | The same tokens as a Tailwind v4 `@theme`, ready to drop in as `src/index.css` |
| `design/_ds/` | The design system bundle |
| `design/reference-screens/` | Screens from todo-app, as reference for look and feel |

### Core tokens

| Token | Value | Use |
|---|---|---|
| `ground` | `#f5ead8` | Page background |
| `surface` | `#ebddc5` | Cards, headers, tab bar, inputs |
| `ink` | `#201e1d` | Text |
| `accent` | `#c67139` | Primary buttons, active tab, links |
| `accent-600` / `accent-700` | `#b2622d` / `#8c491a` | Hover / pressed |
| `accent-2` (moss) | `#7a8a5e` | Second accent |
| `divider` | `rgba(32,30,29,.16)` | Borders and rules |

### Type

- **Headings:** Caprasimo
- **Body:** Figtree 400 / 600 / 700

```html
<link rel="preconnect" href="https://fonts.googleapis.com" />
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
<link
  rel="stylesheet"
  href="https://fonts.googleapis.com/css2?family=Caprasimo:wght@400&family=Figtree:wght@400;600;700&display=swap"
/>
```

### Shape and spacing

- Buttons and inputs are full pills (`radius 999px`), min-height 52px for buttons, 50px for inputs.
- Cards use `radius 28px`, sheets `32px`.
- Spacing steps are multiples of 4.4px (`s1` to `s8`).
- Touch targets are at least 44px.

---

## Stack

_To be decided._

## Getting started

_To be written once there is something to run._

## Layout

```
design/      Organic design system and reference screens
```
