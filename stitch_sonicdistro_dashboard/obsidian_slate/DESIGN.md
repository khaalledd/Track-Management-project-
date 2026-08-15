---
name: Obsidian Slate
colors:
  surface: '#15121b'
  surface-dim: '#15121b'
  surface-bright: '#3b3742'
  surface-container-lowest: '#0f0d15'
  surface-container-low: '#1d1a23'
  surface-container: '#211e27'
  surface-container-high: '#2c2832'
  surface-container-highest: '#37333d'
  on-surface: '#e7e0ed'
  on-surface-variant: '#cbc3d7'
  inverse-surface: '#e7e0ed'
  inverse-on-surface: '#322f39'
  outline: '#958ea0'
  outline-variant: '#494454'
  surface-tint: '#d0bcff'
  primary: '#d0bcff'
  on-primary: '#3c0091'
  primary-container: '#a078ff'
  on-primary-container: '#340080'
  inverse-primary: '#6d3bd7'
  secondary: '#cebdff'
  on-secondary: '#381385'
  secondary-container: '#4f319c'
  on-secondary-container: '#bea8ff'
  tertiary: '#ffb869'
  on-tertiary: '#482900'
  tertiary-container: '#ca801e'
  on-tertiary-container: '#3f2300'
  error: '#ffb4ab'
  on-error: '#690005'
  error-container: '#93000a'
  on-error-container: '#ffdad6'
  primary-fixed: '#e9ddff'
  primary-fixed-dim: '#d0bcff'
  on-primary-fixed: '#23005c'
  on-primary-fixed-variant: '#5516be'
  secondary-fixed: '#e8ddff'
  secondary-fixed-dim: '#cebdff'
  on-secondary-fixed: '#21005e'
  on-secondary-fixed-variant: '#4f319c'
  tertiary-fixed: '#ffdcbb'
  tertiary-fixed-dim: '#ffb869'
  on-tertiary-fixed: '#2c1700'
  on-tertiary-fixed-variant: '#673d00'
  background: '#15121b'
  on-background: '#e7e0ed'
  surface-variant: '#37333d'
typography:
  headline-lg:
    fontFamily: Inter
    fontSize: 32px
    fontWeight: '600'
    lineHeight: 40px
    letterSpacing: -0.02em
  headline-md:
    fontFamily: Inter
    fontSize: 24px
    fontWeight: '600'
    lineHeight: 32px
    letterSpacing: -0.01em
  headline-sm:
    fontFamily: Inter
    fontSize: 20px
    fontWeight: '500'
    lineHeight: 28px
  title-lg:
    fontFamily: Inter
    fontSize: 18px
    fontWeight: '500'
    lineHeight: 24px
  body-lg:
    fontFamily: Inter
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  body-md:
    fontFamily: Inter
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  label-md:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '500'
    lineHeight: 16px
    letterSpacing: 0.02em
  label-sm:
    fontFamily: Inter
    fontSize: 11px
    fontWeight: '600'
    lineHeight: 14px
    letterSpacing: 0.05em
  headline-lg-mobile:
    fontFamily: Inter
    fontSize: 28px
    fontWeight: '600'
    lineHeight: 36px
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  base: 4px
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
  xl: 40px
  gutter: 24px
  margin: 32px
---

## Brand & Style
The design system is engineered for a premium music distribution environment, prioritizing clarity, high-performance utility, and a sophisticated aesthetic. It targets industry professionals and independent artists who require a focused, distraction-free interface for managing intellectual property.

The design style is a hybrid of **Minimalism** and **Corporate Modern**, drawing inspiration from developer-centric tools. It utilizes a "Dark Mode First" approach to reduce eye strain during long sessions and to allow vibrant album artwork to stand out. The interface relies on precise geometry, generous negative space, and a refined "Obsidian" color palette to evoke a sense of authority and reliability.

## Colors
The color strategy employs a layered dark-mode hierarchy. The base foundation is a near-black charcoal, with elevated surfaces rising through subtle luminosity shifts rather than heavy shadows. 

**Primary Violet** is used sparingly for critical actions, focus states, and primary brand moments to maintain its high-impact visual "pop." **Surface-Container** (#111111) is the workhorse for cards and content blocks, while **Surface-Variant** (#181818) provides subtle contrast for hovered elements or secondary navigation. Status colors follow industry standards but are calibrated for high legibility against dark backgrounds.

## Typography
The system uses **Inter** exclusively to ensure a systematic, utilitarian feel that remains highly readable at small sizes. 

- **Headlines:** Use tighter letter spacing and semi-bold weights to create a strong visual anchor.
- **Body:** Standardized at 14px for data-heavy views to maximize information density without sacrificing clarity.
- **Labels:** Small caps or uppercase transformations are used for metadata and table headers to distinguish them from interactive data points.
- **Hierarchy:** Contrast is achieved through weight (Regular to Semi-Bold) and color (Zinc 100 for primary text vs Zinc 400 for secondary descriptions).

## Layout & Spacing
The layout follows a **Fluid Grid** model with a strict 4px baseline rhythm. 

- **Desktop:** 12-column grid with 24px gutters. The sidebar is fixed at 240px, with the main content area expanding to fill the viewport.
- **Tablet:** 8-column grid with 16px gutters. Sidebar collapses into a rail or hamburger menu.
- **Mobile:** 4-column grid with 16px margins. Content stacks vertically.

Standardized padding for cards is 24px, while dense data tables may drop to 12px or 16px vertical padding to optimize screen real estate.

## Elevation & Depth
This design system avoids traditional heavy dropshadows in favor of **Tonal Layering** and **Subtle Outlines**.

- **Level 0 (Base):** #0A0A0A. Used for the overall background.
- **Level 1 (Surface):** #111111. Used for cards and primary containers. Elevated by a 1px solid border of #1F1F1F.
- **Level 2 (Overlay):** #181818. Used for modals, dropdowns, and hover states. These may use a very soft, 10% opacity black shadow with a 20px blur to suggest a slight lift off the page.
- **Interaction:** Hovering over a card should subtly lighten the background color rather than increasing shadow depth, maintaining a flat, modern feel.

## Shapes
The shape language is precise and professional. A "Soft" rounding approach is applied to balance the technical nature of the dashboard with a modern touch.

- **Buttons & Badges:** 6px radius to appear sharp and intentional.
- **Cards & Modals:** 8px radius to provide a structural frame for content.
- **Input Fields:** 6px radius to match the button styling for a cohesive form experience.
- **Icons:** Use a 1.5px or 2px stroke weight with consistent rounded caps.

## Components
- **Buttons:** Primary buttons use a solid #8B5CF6 background with white text. Secondary buttons use a transparent background with a #1F1F1F border.
- **Sidebar:** Navigation items use a 14px Inter Medium font. Active states are indicated by a subtle Violet left-border and a low-opacity Violet background tint.
- **Tables:** No vertical borders. Horizontal borders use #1F1F1F. Row hover state changes background to #181818. Header text uses `label-sm` (uppercase).
- **Badges:** Pill-shaped. "Distributed" status uses a 10% Emerald background with 100% Emerald text. Follow this pattern for all status types.
- **Input Fields:** Background #0A0A0A, Border #1F1F1F. Focus state transitions the border color to #8B5CF6 with a subtle 2px outer glow.
- **Empty States:** Use center-aligned Zinc 400 text with a simple, thin-stroke icon. Avoid heavy illustrations to maintain the professional tone.
- **Skeletons:** Linear gradient shimmer from #111111 to #181818.