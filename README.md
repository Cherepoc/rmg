# RMG

Random Music Generator: generates random, reproducible MIDI songs. The same seed always gives the same song in the
same version of RMG; a new version may turn a seed into a different song.

A song has an unconventionality, from 0, the plainest, to 1, the wildest, and a value of it for each facet of the
music (its feel, groove, fills, form, chords, progression, scale, melody and sound), drawn around the song's, so that
a song can be plain in one way and wild in another. Every choice leans by its facet: a plain song is in one of the
forms songs are written in, in four, in major or minor, its band playing straight through; a wild one takes any
meter, feel, scale or chord, changes key and tempo, plays polymeters and solos.

A song is a sequence of sections, most often verse, chorus and bridge with a pre-chorus now and then, now and then an
intro and an outro of their own. Its parts are drums and up to eight pitched parts: chords, melody, bass, a pad, a
counter-melody, a riff (with a twin that harmonises it), a rhythm part and a solo part. Sections leave parts out,
bring them in phrase by phrase, hold some back until a later section, double lines, play solos and fills, and change
key or tempo, each by a chance of its own. A part plays with its effects (vibrato, bends, slides, a swell, a chorus) and
a song with strong effects, one first and others beside it now and then (an echo by the synthesizer's delay, a tremolo,
a sweep, a pump, a synth's filter or a trance gate); a
driven guitar's part is double-tracked, hard left and right.

A song has a mood too, beside its unconventionality: how dark it is, from bright to dark, and how intense, from calm
to fierce, each drawn within a genre's span or given, leaning the options a genre allows (a darker song's scales and
chords, a fiercer one's tempo, kit, fills and driven instruments).

A genre leans a song's choices towards its idioms: a pool of options or a chance for each choice, at the plain end,
the middle and the wild end, its reverb's room and an insertion effect among them. Forty-seven presets come with the
page (16-bit game, Ambient, Black metal, Bluegrass, Blues, Bossa nova, Celtic, Chamber, Chiptune, Cinematic piano,
Country, Dark jazz, Disco, Djent, Doom metal, Drum and bass, Dub, Dungeon synth, Folk, Funk, Funk rock, Fusion, Heavy
metal, Hip-hop, House, IDM, Jazz, Jazz-funk, Latin, Lyrical guitar, Medieval, Nu metal, Orchestral, Pop, Power ballad,
Psytrance, Punk, Reggae, Rock, Ska, Soul, Symphonic metal, Synthwave, Techno, Thrash metal, Trance and Trap), and the
page's editor makes and changes genres of one's own.

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download), the version `global.json` pins or a later feature band
- Internet access on the first build of `Rmg.WebApi`, which downloads a pinned
  [esbuild](https://esbuild.github.io) for bundling the page (linux-x64; elsewhere pass
  `-p:EsbuildPath=/path/to/esbuild`)

Any MIDI player or DAW can play the generated `.mid` files.

## Quick start

```
dotnet run --project Rmg -- --count 5 --seed 1A
```

This writes five songs to `./songs` and prints the seed it used.

## Command line

```
dotnet run --project Rmg -- [options]

  -o, --output <dir>   Directory to write the songs to (default: ./songs)
  -n, --count <n>      Number of songs to generate, at least 1 (default: 1)
  -s, --seed <seed>    Seed of the randomizer that provides a seed for every song, in letters
                       and digits as the page writes seeds (default: random, printed so the
                       run can be repeated)
  --version            Print RMG's songs' version and commit
  --fingerprint        Print the fingerprint of the songs of the corpus's seeds, which changes
                       when the songs do
  -h, --help           Show this help
```

Every song takes its own seed from `--seed`, so the same `--seed` and `--count` always give the same
files, and a larger `--count` only adds songs to the end. Files are named `song-<song seed>.mid`, and
`song-<song seed>-<preset>.mid` for songs made in a preset, which are other songs than the seed's own.

Exit codes: `0` success, `1` at least one song failed (its seed is printed and the rest still run),
`2` invalid arguments or output directory.

## Versions

The songs' version, such as `0.5.001`, is in `VERSION`. `deploy.sh` compares the songs' fingerprint
(`--fingerprint`) with the one recorded there and, when the songs have changed, bumps the last number and
commits the file; raise the first two by hand for a change worth naming. The version is written into every
MIDI file, with the commit and the seed, shown on the page, and stored with the page's analytics, so that a
seed listened to or rated is known by the songs it was heard as. Beside it `VERSION` keeps the edited songs'
fingerprint (`--fingerprint-edited`), which the deploy commits as it changes without bumping the number, and
an edited song's link names with the number, so that a page says when its takes may sound different. The
deploy refuses a working tree with changes that are not committed.

## Web service

```
dotnet run --project Rmg.WebApi
```

Listens on every interface, on port 5000 by default. See [Settings](#settings).

- `/` is a page that generates a song, plays it in the browser and lets you set and mix it.
- `POST /api/songs/generate` returns a `.mid` file. Every field of the JSON body is optional; an amount is a step from
  0 to 61, and anything left out is the song's own:

  ```json
  {
    "seed": "1A",
    "unconventionality": 40,
    "facets": { "chords": 50 },
    "tempo": 40,
    "parts": {
      "melody": { "instrument": 40, "volume": 32 },
      "drum": { "plays": false }
    },
    "volume": 50,
    "genreName": "Rock",
    "genre": { "meter": { "4/4": 100 } }
  }
  ```

  The seed is in letters and digits, all 64 bits of it; without one a random song is made. A part, by its role's name,
  may be given in or out (`plays`), an instrument (General MIDI 0-127), a volume and a pan; `drumGroups` gives the
  drum groups' volumes, `drumPieces` gives the drum pieces the song
  plays, by name, which make its setup, and `key`, `tempo` and `meter` give those (the tempo by its step from 0 to 61,
  40 to 240 beats a minute with 120 at 31, and the meter by its place in `GET /api/songs/options`). A genre (`genre`, by
  the names of `GET /api/genres/choices`) gives a choice's amounts in whole numbers, one alike at every end or three, at
  the plain end, the middle and the wild end. The response carries the seed (`X-Song-Seed`), the songs' version
  (`X-Song-Version`), the key the genre is kept by (`X-Genre-Key`) and everything the song drew or was given, with every
  part's channel (`X-Song-Settings`). The file is named `song-<seed>.mid`. The server makes as many songs at once as it
  has cores; the rest wait their turn, a client at a time, and are turned away with 429 or 503 when too many wait.
- `GET /api/songs/options` lists the tempos a song may be given, in beats a minute by their steps, the meters, the
  drum pieces with their groups and notes, the scales, and the values of a section's own a section may be set, with
  their kinds, options and ranges, whether one is set for every appearance only, each part's instrument's own
  options, listed first, and the devices of a section's lines, drums and band, each with its group, its part and its
  rows' words (a label, a sentence of help, what may still vary, its ends), which the map builds their rows from.
- `GET /api/genres/choices` lists the choices a genre may name, with their options and the songs' own amounts;
  `POST /api/genres/preview` and `/api/genres/previews` say what a genre's choices make of their options from the
  plainest songs to the wildest, for the editor's graphs; `GET /api/genres/{key}` returns a genre kept by its key.
- `GET /api/version` returns the songs' version and commit.
- `GET /api/soundfonts` lists the soundfonts the server offers, with their licence files.
- `POST /api/tally` records one page event. See [Analytics](#analytics).
- `/admin/` is the operator's area, behind a password: the analytics dashboard (`/admin/api/summary`) and a song's
  description from its link or seed (`/admin/api/songs/describe`). See [The admin area](#the-admin-area).

The player ([spessasynth](https://github.com/spessasus/spessasynth_lib)) is loaded from a CDN, so the page needs an
internet connection.

### The page

- **Playing.** The page loads a song and a soundfont as it opens, so you only need to press play. When a random song
  ends it plays another, unless the autoplay switch beside **Generate Next** is off. **Previous** and **Next** walk the
  list of songs so far, Next past the latest making a new one, and a seed typed under the downloads plays that song.
- **Composition and Parts.** How experimental the song is and every facet, its mood (bright to dark, calm to fierce),
  the tempo, key and meter, under Composition, and every part (as drawn, in or out) and the drums, under Parts with the
  mixer, can be given or left to the song. Changing one remakes the song from the same seed, going on
  from the same place. What changes only how it sounds (a part's instrument, volume and pan, the drum groups, the
  volume) is heard at once. What each setting does is shown under the pointer.
- **Genres.** A genre picked leans the songs to its idioms, and Any genre draws a preset for every new song, named
  under the list. The editor shows every choice as a graph of what the songs draw of it from the plainest to the
  wildest, with what it does, and changes it by its options and their amounts; **Manage** duplicates, adds, imports,
  exports and removes one's own genres.
- **Map & edit** (behind `Editor`). The song's map, in the whole window: its sections in a lane, its chords, and a
  grid of its parts by section. A section's order can be changed (drop, move, play again, put back). A section, a part
  in it, a part's bar pattern, its chord changes or who plays in it, a part across the song, or the drums' fill into a
  section can be drawn again (another take, ⚄ or R), or kept as the song made it under a broader take (K, Shift+K for
  the chords too), in every appearance or in one (A). A part's rhythm, feel, figure and arpeggio can be set per section, whether it plays or rests there, whether it
  solos, and the instrument it plays, and its style (the bass's octaves and cycle, the riff's power chords, chugs, drone and hook, the melody's hook
  and 8ths, the twin lead, its articulation, tremolo and level), the drums' ghost notes, how often their hi-hat rolls, their level and each drum's role; a section's own values at its head (its energy, bars, how its parts come in, its drums' half or double time,
  key, tempo, mode, chords, as the genre's progressions or your own numerals, their pace, and its meter, for every
  appearance) and its effects and tricks (a push, a polymeter, stop time, ensemble hits, a pedal, a turnaround, a vamp, the solos' ways), each on or off; a part left out of the song at its row's head; and the song's own genre, key, tempo,
  meter, mood and facets at the map's corner. A part downloads alone as a MIDI file, over the whole song or one
  appearance of a section. A value a rule of the song plays otherwise, such as a pinned part's rhythm,
  a loop's bass or a calm section's figure, says so and why. Every change is listed under Changes, with Undo and Redo; the link
  carries them in its fragment (`#edits=…&v=…`, `edit` beside them in the editing view), which no server is sent, a link
  holding them in its query read too; one past 2,000 characters, some 20 changes, says so when it is copied, with Save a
  copy. A change whose song the server is too busy for, after the page's tries, is taken back and said not made (an
  undo or a redo not undone or redone). Below 760 px it is a list of the selected section's parts.
- **Rating.** Like or dislike a song; the ratings go with the analytics, by the songs' version.
- **So far** lists the last fifty songs, newest first, kept in the browser; a song walked to keeps its place.
- **Sharing.** The address always follows the song, its settings and its genre,
  `?song=<seed>&settings=<settings>&genre=<key>`, so it is itself a link; **Share** opens the share sheet or copies
  it. Seeds are not kept stable across versions, so after an update an old link can play a different song.
- **Downloads.** The `.mid` carries the mix. A song's reverb room and its insertion effect (a wah or a phaser) are
  Roland GS messages, and its filter the brightness and resonance controllers, which the page's player plays and another
  may not. **Download .mp3** renders the song, at the bitrate beside it, with the mix and the soundfont in the browser,
  with [lamejs](https://www.npmjs.com/package/@breezystack/lamejs) (LGPL-3.0, from a CDN); nothing is uploaded.

## Soundfonts

Playback needs a soundfont. None is in the repository, since good ones are tens of megabytes and not all
can be redistributed.

- **From the server.** Every `.sf2`, `.sf3`, `.sfogg` or `.dls` file in `Rmg.WebApi/wwwroot/soundfonts`
  (or `SoundFontDirectory`) is listed on the page. The first one, or `DefaultSoundFont`, loads
  automatically. With none there, the page only offers the file picker.
- **Your own.** Choose a file in the soundfont section. It is read in the browser and never uploaded.
- **Kept in the browser.** The loaded soundfont is saved in IndexedDB and loads itself next time. The
  checkbox on the page turns this off.

Anything in the soundfont directory is served to everyone who can reach the server, so check the licence
first:

| Soundfont | Size | Licence | Can you serve it? |
| --- | --- | --- | --- |
| [MuseScore_General.sf3](https://ftp.osuosl.org/pub/musescore/soundfont/MuseScore_General/) | 38 MB | MIT | Yes, with its copyright notices |
| [FluidR3Mono_GM.sf3](https://github.com/musescore/MuseScore/blob/master/share/sound/FluidR3Mono_GM.sf3) | 24 MB | MIT | Yes, with its copyright notices |
| [MuseScore MS Basic.sf3](https://github.com/musescore/MuseScore/blob/master/share/sound/MS%20Basic.sf3) | 51 MB | MIT | Yes, with its copyright notices |
| [TimGM6mb.sf2](https://packages.debian.org/source/sid/timgm6mb-soundfont) | 6 MB | GPL-2.0 | Yes, with its licence |
| [GeneralUser GS](https://www.schristiancollins.com/generaluser.php) | 32 MB | [GeneralUser GS v2.0](https://github.com/mrbumpy409/GeneralUser-GS/blob/main/documentation/LICENSE.txt) | Yes, from your own copy, not hotlinked |
| [Timbres of Heaven](https://midkar.com/SoundFonts/index.html) | 285 MB `.7z` | All Rights Reserved | **No**, not without written permission |

MuseScore General is the recommended one. Take the `.sf3`; the `.sf2` is the same soundfont at 206 MB.

Timbres of Heaven sounds best, but may only be served with permission from its authors. You can use it
on a private server, and anyone can load it into the page with the file picker.

### Licence files

A `.md` or `.txt` file ending in `License`, `Licence` or `Copyright` is the licence for every soundfont
whose name it starts: `MuseScore_General_License.md` covers `MuseScore_General.sf3`. A file named just
`License.md` covers the whole directory. The page links the licence next to the selected soundfont.

## How it works

```
seed -> SongGenerator -> Song -> Render -> RenderedSong -> Midi.Write -> .mid
```

- **State decides, `Realizer` realizes.** Music is immutable timelines of events (notes) and of state (velocity,
  tempo, key, scale, chord, a note's scale step, ...), layered from the song to a section, a track, a bar and a note;
  every state kind says how its layers combine. Generation decides the notes as this state; `Realizer` only chooses
  their register from what came before (a chord's voicing, a line's octave), and `Render` plays them.
- **Stages and streams.** `SongGenerator` runs the stages in turn: the tracks, the structure, every section
  (`SectionGenerator`, `PatternGenerator`), the form (`SongFormGenerator`), and then edits of the song put together,
  such as the fills, the lines placed over the whole song, the key changes, the polymeters, the solos and the
  expression. Every stage, section, part and decision draws from a random sequence of its own (`SongStream`), so that a
  change to one leaves what the others draw as it was; `CorpusFingerprintTest` shows when the songs change.
- **Conventionality.** A choice's options carry their weights at the plain end, the middle and the wild end
  (`ByConvention`), and lean by energy or anything else through their odds (`Tilt`); a lean is data on the option.
- **Tracing.** Inside a `StateTrace`, generation records what it decided as values at named points (`TracePoints`),
  which the tests read; without one it records nothing.

The principles the code keeps to are in [`CLAUDE.md`](CLAUDE.md), and the plans and the decisions behind them in
[`ROADMAP.md`](ROADMAP.md).

## Project layout

| Project | Contents |
|---|---|
| `Rmg.Core` | Timelines and state, probability generators, song composition, rendering, MIDI writer |
| `Rmg` | Command line application |
| `Rmg.WebApi` | Web service and page |
| `Rmg.Tests` | Tests ([TUnit](https://tunit.dev)) |
| `Rmg.Tests.Page` | The page driven in a browser ([Playwright](https://playwright.dev/dotnet/)) |

The page's sources are in `Rmg.WebApi/Client`. Every build bundles and minifies them with esbuild into
`Rmg.WebApi/wwwroot`, which is build output apart from `soundfonts`: one JS and one CSS file for each
page, plus the MP3 worker, with source maps, in `wwwroot/assets/<hash>/`. The folder is named by a
hash of its contents, so the server has browsers keep the bundles for good and check the HTML every
time, and a changed bundle is always a new address. Each page carries the build's `git describe` in
`<meta name="version">`. The spessasynth libraries and the MP3 encoder are not bundled; they come
from the CDN as before.

## Tests

```
dotnet build Rmg.slnx -c Release
./test.sh
```

`test.sh` runs the tests in a memory cap of their own (3 GB, or `RMG_TEST_MEMORY`), on all the cores but two and four
tests at a time, as the machine runs other work beside them; it passes its arguments on to the tests. Tests that look
at whole songs share them: `TestCorpus` generates each seed once and keeps it, with its rendering and the trace of its
generation, as far as the cap leaves memory beyond the tests' own work, and makes it again otherwise. A song's `Map` says where its intro, sections and ending are, so tests read positions from it, and
the trace's values (`StateTraceEntry.Value`), not its words. Explicit tests report what the corpus measures, such as
how the solos play (`SoloTest`) or how the sections differ (`SectionDynamicsTest`); run one class, its reports
included, with:

```
./test.sh --treenode-filter "/*/*/SoloTest/*" --output Detailed
```

The page is tested as it is used: `Rmg.Tests.Page` starts the server as it is built, on a port and with analytics of
its own, and drives its pages in Playwright's headless Chromium, which its first run installs into
`~/.cache/ms-playwright`. The page loads its synthesizer from the CDN, so the tests want the network. The browser
wants the system's libraries for it (on Ubuntu `libnspr4 libnss3 libasound2t64`), Liberation Sans as its sans-serif
font, so that a layout measures the same everywhere (`fonts-liberation`), and the small soundfont,
`TimGM6mb.sf2`, in `Rmg.WebApi/wwwroot/soundfonts` (from the Debian package `deploy.sh` fetches). They take about
40 s:

```
./test.sh --page
```

## Settings

Defaults are in [`Rmg.WebApi/appsettings.json`](Rmg.WebApi/appsettings.json). Environment variables
prefixed `RMG_` override them, and command-line options override both:

```
RMG_PORT=8080 dotnet run --project Rmg.WebApi
dotnet run --project Rmg.WebApi -- --port 8080
```

| Setting | |
|---|---|
| `Port` | Port to listen on. Default `5000` |
| `Address` | `any`, `loopback` or an IP address. Default `any` |
| `KnownProxies` | Reverse proxies to trust, comma separated. Loopback is always trusted |
| `SoundFontDirectory` | Where the soundfonts are. Blank means `wwwroot/soundfonts` |
| `DefaultSoundFont` | Soundfont the page loads first. Blank means the first one |
| `AnalyticsEnabled` | Whether to collect analytics. Default `true` |
| `StateDirectory` | Where the analytics are stored. Blank means beside the app |
| `DashboardToken` | Password of the admin area, as the user `admin`. Blank turns the area off |
| `RetentionDays` | How long events are kept. Default `180` |
| `EventsPerVisitorPerDay` | Events accepted from one visitor per day. Default `300` |
| `AnalyticsMegabytes` | How large the analytics file may grow, in megabytes. No default: required, `appsettings.json` sets `4096` |
| `Listening` | Whether songs may be asked for with stages left out, for the page's listening mode. Default `false`; a test instance's |
| `Editor` | Whether the page offers its map of a song (the track editor), asking for a song as JSON with its view. Default `false`; the test site's until it is made public |

An invalid value stops the server at start with a message saying which one.

Keep `DashboardToken` out of `appsettings.json`, which is in the repository; set it in the environment.
Machine-specific values also belong in the environment, since a deploy replaces `appsettings.json`.

## Analytics

The page records timings and how far people get, to find slow spots. `POST /api/tally` accepts an event
name from a fixed list, a few numbers (milliseconds, bytes, seconds) and a short detail, stored in SQLite in the state
directory. Nothing goes to third parties.

- **Anonymous.** A visitor is an HMAC of their address and browser with a secret that changes daily,
  cut to 16 characters. The address is never stored, and no analytics data is kept in the browser.
- **Opt-out.** Browsers sending Global Privacy Control or Do Not Track send nothing but what their visitor tells on
  purpose: a rating, or a listening question's verdict.
- **Events:** `page_open`, `song_generated`, `song_failed`, `soundfont_ready`, `soundfont_failed`,
  `audio_ready`, `play`, `listened`, `mix_changed`, `download_mid`, `export_mp3`, `shared`, `genre_chosen`, `rated`
  and `verdict`, each with the song's seed, version and settings, and the editor's: `map_opened`, `edit` (its kind
  alone, form, take, keep or set, any other refused) and `edited_saved`, and `page_open` of an edited link. Others are dropped. Soundfonts
  are recorded by size and source, not name.
- **Edited songs.** An edited song's events are marked `edited` and kept without its seed, settings or genre, as it is
  no seed's song: the dashboard counts them as editor use, never in a seed's or a version's numbers nor the funnel's
  listening past 30 seconds, and edited songs are not rated.

The script is `tally.js` and the path `/api/tally` because blocklists block `analytics.js` and
`/api/events` by name. Opting out still works as above.

Events older than `RetentionDays` are deleted on start. `AnalyticsEnabled: false` turns it all off.

### The admin area

`/admin/` is served only with `DashboardToken` (`RMG_DASHBOARDTOKEN`) set: the browser asks for the user `admin` and
that token as the password. Without a token nothing under `/admin` is served. Its dashboard
(`/admin/dashboard.html`) shows visitors, load times, how far people got, the songs listened to and rated by version
and by how plain or wild they are, and the server: how long songs took to make and how many waited. Its front page
describes a song from its link or seed.

```
RMG_DASHBOARDTOKEN=$(openssl rand -hex 24) ./deploy.sh --host your-vps
```

Put it in `deploy.env` to keep it between deploys. On the server the analytics live in `/var/lib/rmg`,
which deploys leave alone.

## Deploying

`deploy.sh` builds, tests, publishes and installs the app on a VPS as a systemd service. Copy
`deploy.env.example` to `deploy.env`, set your server in it, and run the first deploy with:

```
./deploy.sh --install
```

`--install` creates the `rmg` account, the directory and the systemd unit; later deploys are just
`./deploy.sh`. A deploy fails if `/api/soundfonts`, or any bundle the pages point at, does not answer after the
restart. Superseded bundle folders stay on the server for 7 days, for pages opened before the deploy.

The app is published as a single self-contained executable for `linux-x64` (about 50 MB), with only
`wwwroot` and the native SQLite library beside it, so the VPS needs no .NET. Set
`RMG_RUNTIME=linux-arm64` for ARM. Failing tests stop the deploy unless you pass `--skip-tests`.

The VPS downloads MuseScore General and TimGM6mb with their licences, if not already there
(`RMG_SOUNDFONTS` changes the list). Deploys never delete the soundfont directory.

The VPS needs `systemd`, `curl`, `rsync`, and SSH key access for an account that can `sudo systemctl`.

| Option | |
|---|---|
| `--host <user@host>` | Where to deploy, if not in `deploy.env` |
| `--path <dir>` | Where the app goes. Default `/opt/rmg` |
| `--service <name>` | Name of the systemd unit. Default `rmg` |
| `--port <port>` | Port to listen on. Default `5000` |
| `--address <where>` | `loopback`, `any` or an IP. Default `loopback` |
| `--install` | Create the account, directory and unit first |
| `--skip-tests` | Publish without testing |
| `--no-soundfont` | Leave the soundfont directory alone |

Re-run with `--install` after changing the port or address. Ports below 1024 work too; the unit grants
the permission for them.

### Behind a reverse proxy

The app has no authentication, so deploys listen on loopback only and expect a proxy in front. A complete
Caddyfile:

```
rmg.example.com {
    reverse_proxy 127.0.0.1:5000
}
```

The app trusts `X-Forwarded-*` headers only from a proxy on the same machine. Name a proxy on another host
with `RMG_KNOWNPROXIES=10.0.0.5` (comma separated for more).

To serve it under a path, use `handle_path`, which strips the prefix (`handle` does not):

```
example.com {
    handle_path /rmg/* {
        reverse_proxy 127.0.0.1:5000
    }
}
```

`--address any` listens on every interface instead; put a firewall in front of it.

## Licence

[MIT](LICENSE) for the source code. Generated songs are yours to use however you like.
