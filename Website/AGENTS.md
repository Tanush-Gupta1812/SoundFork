# AGENTS.md: wellness studio website template (Next.js)

Next.js 16 App Router project, TypeScript, static export (`npm run build` writes `out/`). One-page site for an emotional fitness studio, coach or course creator who sells a group course, live sessions, team workshops and a printed journal. The page is `app/page.tsx`; each section is a component in `components/sections/`; the CSS is in `styles/`, imported by `app/globals.css` in a fixed order (the order is the cascade: keep it). Run `npm run build` after every change: it type-checks and must pass.

## Keep
- Every `id`, `className`, `data-8b-section`, `data-8b-motion`, `data-8b-items`, `data-8b-split`, `data-8b-enter` and `data-8b-fixed`: the CSS and the motion kit read them. Items ordered by `--i` follow their group; counts the CSS fixes are listed under Known limits.
- The motion switch in `app/layout.tsx` (sets `data-8b-live` on `<html>` before the first paint; `suppressHydrationWarning` on `<html>` is there for it) and `components/Motion.tsx` (starts `lib/motion/kit.js` and `lib/motion/scenes.js` once, after hydration).
- The motion kit edits the DOM: `is-in` classes on revealed elements, letter spans in `data-8b-split` text, `--i` on `data-8b-items` children. Do not move such elements into components whose state changes their text or className. `components/ui/IdleBand.tsx` toggles `is-idle` on the quote band directly for that reason: the opening scene adds its own class to the same element.
- Selectors the interactive parts use:
  - `components/sections/Nav.tsx`: `.nav__toggle` `.nav__overlay` `.nav__close` (the overlay has `id="menu"`)
  - `components/ui/AddToCart.tsx` and `Nav.tsx`: `data-add-cart` `.jr-status` `data-cart-count` `data-cart-link` `data-count` `data-label-items` `data-added-text`; the count lives in `lib/cart.ts`
  - `components/ui/ContactForm.tsx`: `.ct-form` `.ct-status` `data-sent-text`
- Selectors the scene scripts use: `.op-band` `.op-band__track` (opening), `.wd-wall` `.wd-cell` `data-face` (words), `.cr-ledger` `.cr-row` (course), `.tm-photo` `.tm-offer` (teams).
- `style={{ '--len': N }}` = characters in that display line, spaces included: `Motivation` is 10, `Fine` is 4, `Together` is 8, `SENTI` is 5. When you change a word, set `--len` to its number of characters.
- The words wall is built for 24 cells (6 by 4 on desktop, 2 columns on phones) and the scene adds a "fine" face to each cell; keep the count or check the wall again. The calendar, the ledger and the quote band read their rows from the JSX; the ledger arm measures each row, so weeks can be added or removed.
- The numerals 1., 2. and 3. are the three steps of joining (free, course, team) and sit in black columns coloured by `--color-2`; recolour them through the variables in `styles/tokens.css`.
- The asterisk after a giant word points to a footnote line in the same section, and hovered links get a small asterisk. Keep the footnote text in step with the word.
- Colours and fonts are variables in `styles/tokens.css`: `--color-1` #ece9e4 (page ground, nav bar, button and card fills, text on black columns), `--color-2` #1c1a18 (text, hairlines, borders, black numbered columns, filled buttons), `--color-3` #57534d (secondary text: captions, footnotes, labels, form labels, FAQ answers), `--color-4` #dcd8d1 (photo frame ground behind images and the hover fill of small boxed links); body text needs 4.5:1 contrast.
- With reduced motion the page must read in full.
- Keep `generator` in the metadata and the "Design: 8B" footer link unless the site owner asks to remove it.

## Replace
- `data-8b-placeholder` (email, phone, social, form) and the Open Graph image and favicon in `app/layout.tsx` and `app/icon.svg`: real value in, attribute out; no value, remove the row.
- Book a class button in the opening (`Opening.tsx`): now #course; owner's target: your course booking or enrolment page, or keep #course.
- Watch live button in the opening: now #live; owner's target: your live stream or channel page, or keep #live.
- Remind me and Book a place links in the live calendar (`Live.tsx`): now #contact; owner's target: a reminder sign-up, the stream page or a ticket page for each event.
- Reserve a seat links in the course footer and in the last calendar row: now #contact in the course footer, #course in the calendar row; owner's target: your checkout or enrolment page for the course group.
- Plan a session button in the teams section: now #contact; owner's target: your corporate booking page or a calendar link.
- Add to cart button in the journal (`components/ui/AddToCart.tsx`): now no checkout: it raises the cart count in the header and shows a line of text; owner's target: your shop or payment link, or a cart that does the real work.
- Cart icon in the header (`Nav.tsx`): now #journal; owner's target: your cart or shop page.
- Instagram, TikTok and YouTube icons in the left rail and the footer: now the home pages https://instagram.com/, https://tiktok.com/ and https://youtube.com/; owner's target: your own profile addresses.
- The form (`components/ui/ContactForm.tsx`, fields `name`, `email`, `topic`, `message`) sends nothing: post `new FormData(form)` to the owner's service (Formspree or similar) in `submit()`, or delete the form.
- The name SENTI (any letter case), the favicon `app/icon.svg`, title and description.
- Photos (7, Unsplash: motivation 1, founder 1, live 1, teams 1, journal 3): `src`, `width`/`height` to the ratio, `alt`, CREDITS.md.

## Ask the owner for
All demo text, never to be invented:
- Course: six weeks, one evening a week, ninety minutes, a group of twelve, $240 for six evenings, the next group starting on 3 November (course, live).
- Course topics by week: Anger, Fear, Sadness, Shame, Joy, All of them, with a line of text for each (course).
- Live show: Thursday Live on Twitch, 8 pm CET, every week, free, no sign-up, recordings online for a month (opening, live, FAQ).
- Calendar: six dated events with titles, formats and prices, including two workshops at $35 and the course group 14; the dates 15 Oct to 3 Nov are demo dates (live).
- Team formats and prices: Half-day reset $1,900 for up to sixteen people, Monthly check-in $650 a month, Two-day retreat from $8,400 (teams).
- Journal: $32, 192 pages, lay-flat binding, A5 linen cover, 84 prompts, a feelings index, ships within three days, twelve weeks of daily prompts (journal).
- Founder: the name Mara Ilić, her title, ten years as a theatre coach, the story of the Thursday night class (founder). The portrait is a stock photo.
- Member quotes with first names and ages: Lea 34, Omar 41, Priya 27, Jonas 52 (opening band). They are invented and must be replaced with real, permitted quotes.
- Claims about outcomes: "thirty feeling words" after the course and "most people speak up by week three" (words footnote, FAQ).
- Qualifications and policy: "led by certified coaches", recordings of each session for the group, the drill sent by email, invoices in the company's name, learning budgets (FAQ).
- Contacts: email, phone, studio address, hours Mon to Thu 10:00 to 21:00, a reply within two working days (contact, footer).
- Free formats: Minute Drills on TikTok and Sunday Circle, an open group with one sentence a week (opening cards).
- Safety note: the footer line that the studio is training, not therapy, and to call the local emergency number in a crisis (footer, FAQ). Keep it and adapt it to your country.

## Known limits
- Without JavaScript the menu button on phones cannot open the overlay and the desktop links are hidden under 900 px. The footer repeats Course, Live, Teams and Journal, but Studio and Contact have no other link there.
- The form and the Add to cart button need your own form service and shop. Without JavaScript neither shows any message.
- Without scroll-driven animation support (Firefox today) or with reduced motion on, the page shows its finished layout: no section holds, the 24 cells show their feeling words without the flip, no ledger row lights, and the quote band is a wrapped list instead of a running line. In Firefox the opening heading line and buttons still play their load-in; with reduced motion they do not.
- The journal scene addresses its three photos by CSS :nth-of-type rules; a fourth photo would stay still unless those rules get a fourth entry.
- Two sections hold while they play (the words wall and the teams photo). At 375 px the teams section is about 1,330 px tall, so the formats and the button sit below the screen until the hold ends, and their rise plays out of sight.
- At 375 px the 24-word wall becomes 12 rows of 2 columns, about 820 px with the heading, while its hold is shorter than on desktop (1.1 screens against 1.5), so the wave runs faster, and on a screen under about 820 px tall part of it plays below the edge.

## Check
`npm run build` passes; 375 and 1440 px; reduced motion on; Firefox shows the finished static layout; console clean (no hydration warnings in `npm run dev`); `data-8b-placeholder` and SENTI left only in class names.

## Tailwind CSS

- Tailwind CSS v4 is installed. The template's own CSS stays in `styles/`; use Tailwind classes for new parts and changes.
- This design's colours as Tailwind names, for `bg-`, `text-`, `border-` and the rest: `neutral` or `surface` #ece9e4, `primary` or `on-surface` or `ink` #1c1a18, `secondary` or `caption` #57534d, `frame` #dcd8d1. Fonts: `font-tiktok-sans`; `font-sans` is the body font. They are defined in `styles/tailwind-theme.css`. Use them instead of Tailwind's stock colours (`blue-500` and so on), so new parts match the page.
- Keep the first lines of `app/globals.css` (`@layer theme, base, template, components, utilities;` and the Tailwind imports). They put the template before Tailwind's utilities, so a Tailwind class always wins over the template's rules. Without them, classes lose wherever the template sets the same property.
- Tailwind's Preflight reset is off on purpose: the page relies on browser defaults in places (link underlines, heading sizes, button padding), and Preflight would change them. So new elements start with browser defaults too: set what you need with classes (`font-normal`, `no-underline`, `border-0`, `p-0`, `list-none`). Do not switch Preflight on.
- New CSS for the template's own classes goes inside `@layer template.sections { ... }`, not unlayered: unlayered CSS beats every Tailwind class.

## UI components

- Build new buttons, links, form fields, panels and badges from the template's own classes, as the existing ones are (the buttons in `components/sections/Opening.tsx`, for example). They carry the page's hover motion and focus styles, which a UI kit's components do not have:
  - buttons: `.m-btn`, `.m-btn-2` (inside: `.m-btn__icon`, `.m-btn-2__icon`);
  - icon buttons: `.m-icon-btn`;
  - text links: `.m-link`, `.m-link-2`;
  - form fields: `.m-field`;
  - panels and cards: `.m-surface`.
- A UI kit such as shadcn/ui, if your builder adds one, is for what the template does not have: dialogs, menus, tabs, date pickers, toasts. Its colour names (`background`, `foreground`, `primary`, `muted`, `accent`, `border`, `input`, `ring`...) and corner radius already point at this template's palette in `styles/tailwind-theme.css`, and a reset in the same file clears browser defaults inside its components only (they carry `data-slot`). Do not paste a UI kit's own colour variables over them.

<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

<!-- BEGIN:nextjs-agent-upgrade -->

## Next.js upgrade reminders

Upgrade reminders emitted by this project's installed Next.js CLI during `next dev` or `next build` are part of the `experimental.agentUpgrade` workflow. Follow these reminders' instructions while respecting user instructions declining upgrades.

<!-- END:nextjs-agent-upgrade -->
