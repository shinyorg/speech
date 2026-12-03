# Shiny.Speech — Working Notes

Guidance for maintaining this repo. Code lives in `src/`, the published Claude Code skill in
`skills/`, and the public documentation site in a **separate** repo at
`~/Desktop/dev/documentation` (rendered to https://shinylib.net/speech).

Shiny.Speech is a cross-platform speech-to-text / text-to-speech and audio capture/playback library
with pluggable cloud providers (Azure, OpenAI, ElevenLabs, Microsoft.Extensions.AI) plus native
on-device recognition.

## Branching & releases

- `main` is the only long-lived branch; work happens on short-lived branches merged into it.
- The package version comes from the **git tag**: push `vX.Y.Z` (or `vX.Y.Z-beta.N`) on `main` and
  `.github/workflows/build.yml` builds that exact version and publishes it to NuGet. **Only tag
  builds publish.** Branch, PR and local builds are `4.0.0-dev` (`<Version>` in
  `src/Directory.Build.props`) and are never pushed. Bump that dev version when starting a new major.
- There is no Nerdbank.GitVersioning / `version.json` any more.

## Documentation site

The public docs live in a **separate repo**: `~/Desktop/dev/documentation` (Astro / Starlight).

- Feature pages: `src/content/docs/speech/*.mdx` (e.g. `architecture.mdx`, `azure.mdx`,
  `openai.mdx`, `elevenlabs.mdx`, `microsoft-ai.mdx`, `custom-provider.mdx`).
- Release notes: `src/content/docs/speech/release-notes.mdx`.
- Menu (sidebar): `src/sidebar-topics.mjs` — add/update the relevant node when you add a feature page.

### Required updates for EVERY fix & feature

A change is not "done" until these are in sync:

1. **README.md** (repo root) — reflect new/changed behavior.
2. **Skill** (`skills/`) — the agent-facing "how to generate correct code" doc; update the trigger
   keyword list when a new provider / public API is introduced.
3. **Docs site** — update the relevant feature page and add a **release note**.

### Release notes

Notes use the `<RN>` component (`import RN from '/src/components/ReleaseNote.astro'`), with
`type="feature|enhancement|fix|chore"` and an optional `breaking` flag. Group under a `## v2`-style
version heading; newest version section stays at the top. Use a `### <version> - TBD` heading for
unreleased work and promote it to a dated heading (`### 2.1 - May 21, 2026`) when cutting the
release.

## Blog posts (only when explicitly requested)

Do **not** write blog posts automatically as part of a fix/feature. Write them **only when the user asks**. When asked to blog a feature, produce **two** posts — first the docs-site version, then adapt it for the personal blog.

### 1. Docs site — `~/Desktop/dev/documentation`

- File: `src/content/docs/blog/YYYY/MM/<slug>.mdx` (current year/month folders; create the month folder if needed).
- Frontmatter:
  ```yaml
  ---
  title: '...'
  description: '...'
  date: YYYY-MM-DD
  authors:
    - allanritchie
  tags:
    - Release        # or Feature, AI, etc.
  ---
  ```
- Body is MDX. Reuse components where relevant, e.g. `import NugetBadge from '/src/components/NugetBadge.astro';` then `<NugetBadge name="Shiny.Speech" />`.
- Voice: product/release-note tone — what shipped, breaking changes, code samples, how to use it. **No hero image** on this site.

### 2. Personal blog — `~/Desktop/dev/blog` (adapt the docs post)

- File: `src/content/blog/YYYY/MM/<slug>.mdx` (note: `content/blog`, not `content/docs/blog`).
- Frontmatter (different schema — see `src/content.config.ts`):
  ```yaml
  ---
  title: '...'
  description: '...'
  pubDate: 'Mon DD YYYY'                          # e.g. 'Jun 15 2026'
  heroImage: '../../../../assets/<slug>-hero.svg'
  tags: ['Shiny', '.NET MAUI']
  ---
  ```
- Voice: rework the docs post into a personal, first-person narrative ("Here's something that shouldn't be hard but is…", "So I built…") — story/motivation up front, not a dry changelog.
- **Hero image is required.** Create `src/assets/<slug>-hero.svg`:
  - SVG, `viewBox="0 0 1200 630"`, `width="1200" height="630"`.
  - Match the house style: dark navy/indigo gradient background (`#0f172a` → `#1e1b4b`), cyan/green/violet accent gradients, subtle glow filters, the feature name as the headline. Crib an existing one (e.g. `datasync-hero.svg`, `documentdb-orleans-hero.svg`) as a starting template.

## Blazor sample embedded in the docs ("Try It In Blazor")

The docs site (`~/Desktop/dev/documentation`, shinylib.net) hosts pages of `samples/BlazorSample` live inside documentation pages. The sample stays deployed **cross-origin** at `https://shinyorg.github.io/speech/` (`.github/workflows/deploy-blazor-sample.yml`); the docs load a page in an iframe with `<BlazorSample app="speech" route="<route>" />` (`src/components/BlazorSample.astro`, sample URLs in `BLAZOR_SAMPLES` in `src/consts.ts`). Pages embedded today: Speech, Chat, Aura and Settings (Agent is left out: CI builds without it).

- **`?embed=1`** makes `App.razor` swap `MainLayout` for `Layout/EmbedLayout.razor` (detected once by `Layout/EmbedMode.cs`, so in-app links stay embedded). EmbedLayout drops the sample's navigation and hides a page's first `<h1>` (the docs page has the title). Anything a page needs from `MainLayout` (a service host, a startup call) must be in EmbedLayout too.
- **`wwwroot/js/embed.js`** talks to the docs page over `postMessage`: it sends `shiny-embed:ready` and `{ type: 'shiny-embed:size', height, fill }`, and accepts `{ type: 'shiny-embed:theme', mode }` (put on `<html data-theme>`) and `{ type: 'shiny-embed:navigate', route }` (a sample route only) from shinylib.net / localhost. `?theme=` sets the starting scheme. The same protocol is used by every shinyorg sample — change it in all of them and in the docs component together.
- **Sizing:** The pages are a phone-style app screen, so EmbedLayout wraps them in `.page-content.demo-fill`: the docs keeps the frame at a fixed height and the screen scrolls inside it. It also restores saved cloud-provider credentials, as MainLayout does — keep the two in step. The app is dark-only, so its background is not made transparent. A page that scrolls itself marks its root `.demo-fill` and the docs keeps the frame at its fixed height instead.
- **Routes are a public contract.** The docs link these routes; renaming or removing a page breaks a docs page, so update the docs repo in the same change.

