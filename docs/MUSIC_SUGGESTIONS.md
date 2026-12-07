# Music suggestions for the timeline's footage — research (Phase 66, D086)

*2026-12-01. FU-MU.1 (the product owner, 2026-11-30). Research only — no product code before the owner's answers (D086 §3).*

## 1. The feature (the owner's words, 2026-11-30)

A «Моменты ▾» item. It looks at the **selected clips, or with nothing selected the whole timeline** — never at the moments: the
timeline may hold pieces added by hand, and «Найти моменты» may never have been used. Mainly for **non-bouldering videos**
(trips, everyday footage). The footage is split into segments (e.g. 5); for each a free track fitting its character (calm for a
landscape, driving for an intense part); per segment a **top 5** to listen to online and pick from; any segment's track can be
replaced by a similar one. Popularity / trends of the free catalogues may weight the order.

## 2. What exists

- **Music on the timeline** (D017, D025, D032, D045 §7): an audio track, volume, trimming, fades, export — audited end to end in
  Phase 29. A suggested track ends up there as an ordinary audio file; nothing new is needed for playing or exporting it.
- **The moments' analysis** (D082, `HighlightAnalyzer`, `HighlightFeatures`): per second of a file — people on the key frames
  (count, tallest share), the sound's loudest level (dB) and spectral flux; cached in `cache\highlights`; key frames only
  (≈ 2–2.4 min per hour of 4K). It has **no motion measure** and no scene type.
- **No network access** in the application today (no `HttpClient`; the models of the web Setup are fetched by the installer).
  The feature would be the app's first online function.

## 3. Sources (checked 2026-12-01)

| Source | API | Music metadata | Licences | Notes |
|---|---|---|---|---|
| **Jamendo API v3** | yes, `client_id` per application | tags / fuzzytags (genre, mood, instrument), **`speed` verylow…veryhigh**, vocal / instrumental, duration filter, **popularity / listens / downloads per week / month** (order or boost), `tracks/similar` | per track CC (BY, BY-SA, BY-NC…, BY-ND…); filters `ccnc`, `ccnd`, `ccsa` | stream URL `audio` (mp3 96 kbit/s or VBR); a download URL only where `audiodownload_allowed`. **API free for non-commercial use only** («commercial advantage or any monetary compensation, … advertising»), else a quote from Jamendo. Attribution: the artist, Jamendo as provider, a backlink per track. No offline cache of the catalogue. The public test `client_id` from the docs is **suspended** (checked: error 11) — a live check needs our own registration. |
| **Openverse** (WordPress) | yes, **anonymous** (100 requests / min, 1 000 / day per IP — checked from the headers) | the same Jamendo tracks (≈ 645 000) with their tags incl. `speed_*`, genres, duration, licence; `category=music`; `/audio/{id}/related/` (10 similar) | `license=by` etc. filters the search (the related list is **not** filtered — we filter it) | no popularity; at most 240 results per query anonymously; the audio URL points at Jamendo's storage, so Jamendo's terms still apply to the files. Checked live: `q=calm&source=jamendo&license=by` → 90 tracks. |
| Freesound | yes (token; OAuth for originals) | sounds and samples, little music | CC0 / BY / BY-NC | API free for non-commercial use only; mostly effects — not a music source. |
| Pixabay Music | **no** (the API has images and videos only) | — | Pixabay licence | not possible without scraping (forbidden). |
| YouTube Audio Library, Incompetech, FMA | no public API (FMA's closed) | — | — | not possible. |

**Conclusion:** the realistic catalogue is **Jamendo** — directly (popularity, similar tracks; needs our `client_id`) or through
Openverse (no key, no popularity). Both deliver the same tracks.

### Licences and the owner's videos

- **CC BY** — usable in any video, also a monetised one, with attribution. The safe set.
- **CC BY-SA** — putting music to a picture is an adaptation under CC 4.0: the video would have to be released under BY-SA too.
- **…-NC** — no monetised video (YouTube with ads, sponsorship).
- **…-ND** — cutting and putting it to a picture is arguably an adaptation — not allowed.
- Every placed track keeps its title, artist, licence, licence URL and Jamendo page; the credits text is generated for the video's
  description.
- YouTube's Content ID may still claim a CC track registered by its artist elsewhere — the credits are the user's answer to a claim.

## 4. The footage's character

Per second of each file, from what is cheap:
- **motion** — the mean difference of small (e.g. 160 px) grey pictures 2–4 per second (new; decoding at a small size is cheap);
- **cuts** — the clip boundaries on the timeline and sharp picture changes (new, from the same pictures);
- **sound** — loudness and flux (exists, D082);
- **people** — count and size (exists, D082).

These give an **energy 1–5** per second → segments where the energy stays alike (at least ≈ 20–30 s, boundaries snapped to the
clips' cuts) → per segment `speed` (1 → verylow … 5 → veryhigh) and mood tags (calm / peaceful / ambient … energetic / epic /
action). A scene type («landscape», «city», «sport») needs an image model (e.g. a CLIP / SigLIP class — measured in D082 without
gain for the moments; a new model needs a licence check and adds size) — an optional later step.

## 5. A possible design (to be confirmed)

1. «Моменты ▾ → Подобрать музыку…» — a window over the selected clips / the whole timeline: «Анализ…» (cached per file).
2. Segments in a list (time, energy, a short label «спокойно» / «активно»), each with its top 5: title, artist, length, licence;
   ▶ plays the stream; «Похожие» replaces the list by similar tracks; the user can move a boundary, join or split segments.
3. «Применить» — the chosen tracks downloaded (only `audiodownload_allowed`) into the project's folder, placed on a new audio
   track under their segments, trimmed with fades between them (one Undo); the credits text copied / shown in the export.
4. Offline or the service refusing → a plain message; everything else works as before.
5. Sent to the service: only tags / search words and track ids — never frames, names or paths.

## 6. Effort

≈ 7–10 days: the API client and the licence / credits model 1.5–2; the motion analysis and the segments 2–3; the window (list,
playing the stream, similar, boundaries) 2.5–3; downloading and placing with fades, Undo 1–1.5; tests and the manual plan 1.
