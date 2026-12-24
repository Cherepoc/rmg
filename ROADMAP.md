# Roadmap

What is to be done, what listening is to settle, the ideas parked and the decisions that keep what is built so. What
is built is described where it is built, in the code, and its numbers are in the commits that made it; an entry here
is removed once it is built, its leftovers kept under *Open work*.

## Priorities

1. **The track editor** (P1, first, by the owner on 14 December 2026; *Track editor*): its phases in their order, the
   smallest editor (0, 1a, 1b, 2a, 2b, RF) first.
2. **The rules on the other corpora** (P1, *Older rule failures*): none failing at five offsets (19 October 2026), and
   at 2300000000 four traced and fixed (28 October), at 3141000000 seven (1 November): a drum solo's first hit clearing
   the fill's kick before it, three tests reading what their rule is not about (a trade's other soloist, a pre-chorus
   played as a drum solo, a gated part's held chords) and three samples widened, at 4200000000 two (2 November), a
   doubling cut at its last note and a sample widened, at 930000000 and 947000000 nine (3 November): a gated part's
   chords held into the drums' turns, a build leaving out a line that improvises notes later, an ornamented note marked
   strummed, three tests reading what their rule is not about (a solo over no melody, a riff's dive, an intro of
   entries) and three samples widened or given their rare case, at 5600000000 twelve (7 November, *Older rule
   failures*), at 6700000000 eleven (17 November), at 7800000000 six (24 November); the suite at another offset now and
   then. Since 30 November 2026 the whole suite runs on the day's songs (`test.sh`, review #236), a filtered run and the
   commit's measure at 0.
3. **Listening** (P1, alongside): every deployed question answered or let go of before the next round, the rounds
   built by the rules of the full review's skill (a song without that changes the device alone, a difference measured
   before it is asked). The review of 16 October's queue (`rmg-reviews/2026-10-16/plan`, the package `listening`):
   the seventh round's nine decided by genre judgment and retired (19 October), and the rest of the queue reviewed
   against the genres' conventions on 19 October (*Genre conventions*, built); the eighth round (`metal-vibrato`,
   `string-vibrato`, `stickings` #341) answered, kept and retired on 19 October, no round deployed; the shared solo played together (#136), the same
   without in 19 of 24 Symphonic songs as the twin set its soloists together over it, kept, the twin joining a soloist
   alone since (19 October). The *Listening*
  backlog judged against the conventions on 19 October, its changes built (*Bends and vibrato*).
4. **The ratings report** (P2, *Listening data*) once the dashboard shows songs rated enough; the default genre by
   the ratings with it.
5. **The plan of 26 October 2026**, in its order: the choices after the notes, the instruments' and the expression's,
   moved before them (*Decisions after the notes*), the instruments first as they change what is heard; a Post-rock
   preset, asked for by the owner, its devices the existing ones and its gaps measured (*A tremolo through the song*, the
   accelerating tremolo into a lift first among them); then the guitars' plan (*Guitars as players play them*), the
   rest of Jazz's cycle (*From the review of 22 October*). The review's record was closed on 27 October.
6. **When the need shows** (P3): the leftovers and the put-off items under *Open work*, each by what listening says,
   with its reason; no new presets but those the owner asks for.
7. **Parked** (P4): kept for their reasons, not planned.

## Listening

What listening is to settle: each a question, its measure, what it decides, and where the page's listening mode asks
it, `?listen=` its id on the test instance (`ListeningQuestionsTest` writes them, the dashboard tables the verdicts, by
song too). The questions not yet asked wait in one queue (`ListeningQuestionsTest.Queue`, 22 November 2026), a new one
put on its end; the round is its first ten (`Round`), the rest unwritten, and Chiptune's four, asked in the
twenty-fourth round, taken off it; the twenty-fifth round (22 November 2026), its first ten, answered by 29 November and taken off it, `ballad-suspension` put back on its end to be heard again; the twenty-sixth round (29 November 2026), ten by its deploy, answered by 2 December and taken off it but `soul-four-to-the-bar`, unanswered as its chords were heard broken (fixed, f8128c47) and left at the queue's head; the twenty-seventh round (2 December 2026), its first ten, answered by 6 December and taken off it but `ballad-octave` and `trap-triplet-flow`, heard the same in three and two songs for faults found in their songs (fixed) and asked again as the twenty-eighth round (6 December 2026), with the two devices no question had asked, Trap's hi-hat rolls (`trap-hat-rolls`, 0.15, a device of few places) and Hip-hop's sections looping the first's chords (`hiphop-loop`, 0.91), and six whose choice no question had switched by name, asked on the owner's word (6 December 2026): Symphonic metal's soloists together (`symphonic-solo-together`, 0.46), Trance's intro entering over the whole first section (`trance-intro-section`, 0.94), Medieval's fourths (`medieval-fourths`, 0.33), Fusion's own Lydian (`fusion-lydian`, 0.22, from 0.09), Metal's fills over a double kick (`metal-fill-double-kick`, 0.05, a device of few places) and Post-rock's measured tremolo (`postrock-measured-tremolo`, 0.54), the queue's ten, answered by 6 December and taken off it but `trap-triplet-flow`, its triplets not heard under Trap's drums and bass, asked again with the melody at 70 in both (0.32, from 0.22) as the twenty-ninth round (6 December 2026), answered by 7 December and taken off it; the thirtieth round (7 December 2026), the seven questions the day's devices queued, answered by 7 December and taken off it; the thirty-first round (7 December 2026), three devices no question had asked: Jazz metal's 13/8 (`jazzmetal-13-8`, 1.51), its scale of both sevenths (`jazzmetal-both-sevenths`, 0.15, faint) and a Rock section's drum roles moving by its energy (`rock-drum-roles`, 0.33; 58 places of its trace's with nothing differing a bar either side, traced the same day to sections whose drums play nothing and to moves the kit makes anyway, a time role it would fill with the hi-hat whose own it is, the device as built, its songs those heard), answered by 7 December and taken off it, the queue empty; the thirty-second round (8 December 2026), Hip-hop's and Trap's four questions put at the queue's head with six devices no question had asked, deployed 9 December, accepted whole on the owner's word by 12 December and taken off it, the queue the four left and Surf's tremolo carried through its rests behind them (`surf-tremolo-through`, 0.28), and IDM's retune as a loop's (`idm-loop`, 0.74; `idm-hook`, 0.29, 12 December 2026), the seven deployed as the thirty-third round (12 December 2026), accepted whole on the owner's word the same day and taken off it, the queue empty. Punk's band rushing ahead of the beat (`punk-rush`, pocket.laidBack 10 against 33) measured too faint to ask
(0.00), a timing of a few milliseconds the measure does not hear, to be heard by hand. A question's songs are those of the corpus's first 24 that play its device where it is heard
the most, by how much its song with the device and without differ as heard (`HeardDifference`), from a pattern's start
in the sections its device plays in; its song without lays its patch over the genre's options. Done for a version when
every question is answered or let go of. The seventh round (18 October 2026) asked nine of the review of 16 October's
queue and was retired on 19 October, each decided by genre judgment, side B (see *Decided by genre judgment*);
`symphonic-hits` (#371) differed 0.02, too faint to ask. The eighth round (19 October 2026) asked three, Metal's fast
vibrato a step wide (`metal-vibrato`, 0.12), the strings' vibrato sung soon (`string-vibrato`, 0.46) and a drummer's
stickings against the songs' own (`stickings`, #341, 0.34), and was retired the same day, each kept. The ninth round
(20 October 2026) asks three of the expressive lines' built devices, each switched off by a genre choice of its own
(`soloLanding`, `sequence`) or the riff's: the song's riff in Rock (`song-riff`, taken off the same day and the device reverted: its copies, a riff re-fitted to
each section's chords, came across as no riff at all, see *The riff's uses*), a solo's run landing on the
change in Rock (`solo-landing`, 0.29) and a melody's later bar on its first's rhythm in Pop (`melody-sequence`, 0.20);
the riff's turnaround in the Blues measured too faint to ask (0.07, from 0.02), and the melody's phrase swell, the
solo's ceiling and the riff's power chords by the section's energy no choice's to switch off; retired on 21 October,
both its questions not told apart and kept, to be heard again. The tenth round (21 October 2026) asks four of the steadiness plan's, each against none: Metal's songs leaving their time (`metal-feel`, 1.28), Thrash's (`thrash-feel`, 1.21), Metal's stops (`metal-stops`, 0.37, whether stop time on every return is too often) and Thrash's breakdowns (`thrash-breakdown`, 0.84); retired the same day, each kept, the songs with preferred 6-0, 5-1, 6-0 and 5-1. The eleventh round (21 October 2026) asks a stop-time section's later appearances stopping again now and then against every time, in Metal (`stop-returns`, 0.27); the Blues' late bends measured too faint to ask (0.06), a note's pitch alone differing, to be heard by hand. Retired the same day, `stop-returns` accepted by the owner and kept as built. A question listens only in the sections its device plays in, not
every section of its kind: `celtic-solo` was heard at a violin's solo where the song with the harmonica played none. The review of 22 October's first round (23 October 2026) asks nine of its queue beside
`funk-rhythm`, each against none in the genre whose idiom the device is, the devices of a few places asked however faint
their measure, heard from where they play: the surf drop (`surf-drop`, 0.04), Jazz's chromatic approach
(`jazz-chromatic`, 0.03), IDM's 64ths (`idm-64ths`, 0.05), Rock's riff turnaround (`rock-turnaround`, 0.11), Techno's
kick-out (`techno-kickout`, 0.04), Soul's reharmonised chorus (`soul-reharmonised`, 0.33), Metal's verse over the
intro's riff (`metal-verse-riff`, 0.92) and its riff section (`metal-riff-section`, 1.26), and Dark jazz's half time
(`darkjazz-half-time`, 0.40); Hip-hop's verses resting the melody next. Answered on 24 October 2026, every device heard
and kept: the surf drop 6-0, the chromatic approach 5-0, IDM's 64ths 5-1, the riff turnaround 4-0 (two the same, its
strum turning the riff's every later stroke fixed since), the kick-out 6-0, the riff section 6-0 and the half time 6-0;
Soul's reharmonised chorus skipped, its melody sung as before over the new chords since, to ask again; the verse over
the intro's riff asked again, the intro playing the riff it repeats since. Retired the same day, every device kept: the
verse over the intro's riff 6-0, the surf drop 12-0 and the riff turnaround 9-0 (three the same) over both its songs,
Funk's soloist riffing 7-1 (one can't tell). A question's songs are listened at where the two songs' difference holding
its device's place starts, after a stretch alike, a build or a pickup into it among the device's, from the bar before,
rather than seconds before a place or a pattern; a place where nothing differs within a bar of it is reported and never
asked. The second round (24 October 2026) asks Soul's reharmonised chorus again (`soul-reharmonised`, 0.35), Hip-hop's
verses resting the melody (`hiphop-verses`, 0.39), a Folk tune faster and fuller (`folk-tune`, 0.32), Pop's hook intro
(`pop-hook-intro`, 1.36) and its silent drop before a chorus (`pop-drop`, 0.44), Ska's strong effect against none
(`ska-effect`, 0.47) and the Blues riff's power chords against single notes (`blues-power-chords`, 0.21); the song with
the device given a patch of its own where the preset lacks it. Answered the same day: the resting verses, the hook
intro, the silent drop and the power chords 6-0 and the strong effect 5-0 (one can't tell), Pop taking its hook intro
(40-40-10) and its silent drop (0-10-20) since, the echo never on a bass's low notes since; the fuller Folk tune 2-2,
asked again; Soul's reharmonised chorus heard singing another tune, its substitutes decided around the melody as it
would be without them since, a chord keeping its own where a strong note of the tune does not fit the substitute, the
tune note for note the song's without, asked again. The
third round (24 October 2026) asks those two beside two cuts, each against none: a Cinematic piano melody's double
stops on its downbeats (`piano-double-stops`, #64) and a Funk part's articulation variants (`funk-articulation`, #59),
each a genre's choice since (`lineChords`, `articulationModes`), the songs as they were. The tremolo-picked note
(`articulation.tremolo`, #352) was heard in Surf as `surf-tremolo`, 6 to none, and in Black metal, both kept. The ninth
round of 22 October's review (29 October 2026) asks Funk's guitar, its chords open on the clean guitar and its dead notes
muted, against the part on the muted guitar as it was (`funk-guitar`, 0.82), a Funk bass slapping its accents against
never (`funk-slap`, 0.07, a device of its accents' places, heard from them, its places a section's that slaps its accents
and not one switched to a slap bass), and Cinematic piano's tempo at a phrase's edges against steady time
(`film-rubato`, 1.19, every note after a breath moved by it); answered the same day, each kept, and retired. The tenth
round (30 October 2026) asks a heavy section heard as it is and then coming back louder turned, each against none: Post-rock's
guitars driven at the return (`postrock-heavy-return`, 0.72) and Cinematic piano's held strings bowed in tremolo
(`film-bowed`, 0.30, `louderForms.strings`: a heavy appearance's string ensembles on the pad and the chords on General
MIDI's tremolo strings, held whole, Orchestral's and Cinematic piano's 40-60-70, Symphonic's 30-50-60, Post-rock's
30-40-50, the songs' own 0-10-25; a line left as it is, whose tune a tremolo would blur); answered on 1 November 2026, each kept, and retired. The eleventh round (1 November
2026) asks the four devices built the same day, each against none: Doom tuned down to C (`doom-tuning`, 0.86, against E),
Jazz's walking bass (`jazz-walk`, 0.43, against its own line and its halves), Cinematic piano's cadenza (`film-cadenza`,
1.03, against its other endings) and Rock's I–♭VII–IV–I (`rock-loop`, 0.58, against its chords drawn); answered on 2
November 2026, `doom-tuning`, `jazz-walk` and `rock-loop` each kept 6 to none, and retired; `film-cadenza` liked as a
device, but its last hit heard uneven, its bass cut short while the pad rang on: every ending's final chord, a pad's held
to its next change and a phrase's held last note added their own hold to the ending's (`HeldDuration` additive), fixed,
the cadenza's last chord then held its bar by the whole band rather than struck as a button, and asked again. The
twelfth round (2 November 2026) asks it (`film-cadenza`) and three of the named progressions built the same day, each
against its chords drawn: Pop's axis (`pop-axis`), Trance's axis in minor (`trance-minor-axis`) and Surf's Andalusian
cadence (`surf-andalusian`); answered on 5 November 2026, each kept 6 to none, and retired. The thirteenth round (5
November 2026) asks nine of the review of 3 November's questions, each against the device off or at the songs' own:
Orchestral's drum marks at its amounts against the songs' own (`orchestral-marks`, 0.28), Techno's mutating groove
(`techno-mutation`, 0.09, a device of few places), Funk's riff landing on a chord at a section's start
(`funk-riff-chord`, 0.02, few places), Disco's counter-melody run (`disco-run`, 0.01, few places, kept once on 15
October), a Jazz solo's runs landing on the change (`jazz-landing`, 0.23), Jazz's solos each its own line against half
replaying the head (`jazz-solo-own`, 0.40), Rock's instrument switches (`rock-switch`, 0.58), a swung Soul song
shuffling its 8ths against its 16ths (`soul-shuffle`, 0.35) and Chiptune's lead gliding (`chiptune-glide`, 0.06, few
places). Not asked: Trance's energy by intensity (#47), its device kept twice already (`trance-fierce`, `trance-calm`)
and its `moodEnergy` entry the same as the songs' own in 24 of 24 drawn songs, differing only toward the wild end, where
the songs' own follow the intensity half the time and Trance's always, which a question over drawn songs would not hear; Lyrical guitar's cascade at 40-60-80 (#300), which played in 4 of 64 songs against 2, a share to set rather than
a question. Found building it, and fixed: the solo's landing trace recording a trading soloist's landings in another's
turns (17 November 2026, `SoloLines.TraceLandings`), the instrument switch's trace recording a switch no note of its
section takes (17 November, `InstrumentsOverTime.Takes`), and `HeardDifference` sampling a glide too coarsely (5
November). Answered on 5 November 2026, each 6 to
none but Techno's mutation, 5 to none (one the same): the drum marks, the mutation, Funk's riff chord, Disco's run, the
Jazz solo's landing and Rock's switches kept, and the three asked as a change preferred, made on 20 November (2a398569, 56da4232, 0184638a): Jazz's solos each
its own line (`solos.own` 0-85-100 in the presets whose solos improvise), Soul's 8ths shuffled (`feelValues.sixteenths`
0) and Chiptune's glide (0-10-20, 16-bit game's 0-5-15); retired. The fourteenth round
(5 November 2026) asks nine more of the review's, each against the device off or at the songs' own: IDM in a form of its
own (`idm-form`, 1.95, formChances.forms 50-30-0 against 100-70-0), Cinematic piano's ornaments (`film-ornaments`,
0.74), Folk's key changes (`folk-key`, 0.97), Funk's fade (`funk-fade`, 1.45, four of its places nothing differing a
bar either side, the songs asked those heard), Black metal's blast leaned to (`blackmetal-blast`, 0.24, own 40-60-80;
ten places nothing differing, the trace's blast sections whose drums sound as without), Pop's tune faster and fuller
(`pop-tune`, 0.19), Pop's melody sequence again (`pop-sequence`, 0.19, from 0.09; not told apart in the ninth round),
a Jazz drum solo over the band's hits (`jazz-drum-hits`, 0.19, six songs of 128) and the Blues' late bend at 50 on both
sides (`blues-late-bend`, 0.06, a device of few places). Left for a round with its code: the chords on a second clean
guitar beside the melody's (#51), a trill's neighbour a step (#74) and a calm section's lead turned clean (#92), asked
in the sixteenth round.
Answered on 7 November 2026, every one 6 to none for the device (the blast 12 to none, over twelve songs) and retired:
IDM's form of its own, Funk's fade, the blast leaned to and Pop's tune faster and fuller taken into their presets
(IDM's `formChances.forms` 50-30-0, Funk's `ending.fade` 80, Black metal's `figure.ground` own 40-60-80, Pop's
`rhythm.melody` fullness 65, its speed 60 moving no step and taken out on 29 November 2026, review #282, so that
the faster half was never heard); Cinematic piano's ornaments, Folk's key changes, Pop's melody sequence
(told apart this time), Jazz's drum solo over the hits and the Blues' late bend kept as built. The fifteenth round (7
November 2026) asks the solo lines' patterns, each switched off by a choice of its own (`soloPatterns`, the songs' own
100 at every end, no preset's) and heard from the gestures whose notes differ: a Metal soloist's own figures, turning
or a tapper's wide one, against its shapes' plain ones (`solo-figures`, 0.47), a Rock run's figure played two to four
times and the rest held against its cells run to the end (`solo-repeats`, 0.49), and a Blues soloist's silences after
its held notes and licks against a pause as likely right after a run (`solo-settles`, 0.34); answered the same day,
the figures and the repeats 6 to none and the silences 4 to 1 (one the same), each kept and retired. The sixteenth
round (7 November 2026) asks two of the review of 3 November's left for a round: a part kept apart from the melody's
instrument where its genre's pool favours the same one (#51), Surf's chords on a second clean guitar beside the lead's
against its pool as it is, a jazz guitar, an organ or the muted guitar (`surf-two-guitars`, 0.52), and Post-rock's
against a jazz guitar or the piano (`postrock-two-guitars`, 1.24), each its chords' pool patched to the clean guitar
alone; and a calm section's lead on a driven guitar turned clean with its guitars (#92, `louderForms.leads`, built the
same day, the songs' own none), in Doom against the lead kept distorted (`doom-calm-lead`, 0.71). #74, a trill's
neighbour a step, not asked: it plays only in harmonic minor's and the Phrygian dominant's wide steps, unmeasured. Added the same day, three of the backlog's asked by
patches alone: Rock's solo on the organ against the guitars (`rock-organ-solo`, 0.50), Orchestral's lift over a phrase
against the middle's (`orchestral-swell`, 0.60, dynamics.lift 100 against 50) and Funk's vamps against none
(`funk-vamp`, 0.70); Metal's calm sections taken out again, settled (calm sections kept, 8 to 16 October) and its id
round 7's, a question's id never reused. Answered the same day, each side with 6 to none (`surf-two-guitars` 5 to
none) and retired: a part sharing another's instrument where it is its genre pool's favourite (`InstrumentRole.Apart`,
where the genre gives the pool, the songs' own kept apart, 74 of 463 other songs changed and none of the corpus's, among
them a metal band's riff and chords both on the distorted guitar and a rock band's counter-melody on the lead's clean
guitar, to be heard), every preset whose quieter sections turn calm given
`louderForms.leads` 100, Rock's solo organ raised to 20-30-40, and Orchestral's lift and Funk's vamps kept. The
seventeenth round (7 November 2026) asks three of the backlog's: a Rock soloist's margin over the band against level
with it (`rock-solo-margin`, 0.59, `dynamics.solo`, built the same day, the songs' 0.06 at its middle), a wild Hip-hop
song's swing at its genre's heaviest against as drawn (`hiphop-wild-swing`, 0.15, its feel facet 0.6 and more, faint as
timing measures), and the dark presets' mood, Symphonic metal's and Dungeon synth's own against the darkest
(`symphonic-darker`, 0.76, `dungeon-darker`, 0.80; their chords sounding major 48% and 43% at their own mood,
`MoodReportTest`, Doom's 24%). Answered the same day, each 6 to none (`hiphop-wild-swing` 5, one unsure) and retired: the
soloist's margin kept, a swing's amount leaned by the feel facet as a genre's shift is (`Groove.FeelLean`, 46 of 256
songs changed), and Symphonic metal's mood moved to 20-100 and Dungeon synth's to 40-100. The eighteenth round (7
November 2026) asks three of the backlog's, each against its preset's choice at none or the middle: Rock's shuffle
against straight (`rock-shuffle`, 0.60, feelChances.swing 5-20-25), Rock's lean to the ♭VII (`rock-flat-seven`, 0.48,
rootDegree.seventh 75 against 50) and Metal's to the ♭VI (`metal-flat-six`, 0.62, rootDegree.sixth 75 against 50);
Pop's lift over a phrase measured too faint to ask (0.14, 70 against 50). Answered the same day, each kept 6 to none,
and retired. The nineteenth round (7 November 2026) asks three, each one option alone against another: Djent in 13/16
against 4/4 (`djent-thirteen`, 1.93), a wild Rock song in an odd meter against 4/4 (`rock-odd-meter`, 1.87, its feel
facet 0.6 and more) and Metal in harmonic minor against natural minor (`metal-harmonic-minor`, 0.79); a genre naming an
option at none at every end found to leave nothing to draw a section's own meter or a borrowed scale from, an option
named at none since left out of the pool (`Genre.Pool`). Answered on 8 November 2026, each with 6 to none, and
retired: Djent's 13/16 raised to 0-5-20, Rock's odd meters at the wild end to 35, 25 and 15 (7/8, 5/4, 7/4) and Metal's
harmonic minor to 40-55-70. The twentieth round (8 November 2026) asks two of the backlog's: Pop's last chorus twice
against once (`pop-last-twice`, 1.36, lastRepeat.songs 100 against 0) and Pop's sections differing in energy as far as
they go against its own (`pop-more-contrast`, 1.21, dynamics.contrast 100 against 70);
a melody's double stops not asked again, settled (`piano-double-stops`), nor a counter-melody's run (`disco-run`).
Added the same day, one more: a Celtic flute soloist's margin over the band against none (`celtic-flute-margin`,
0.74, the margin kept for Rock's guitar, a flute's the backlog's own question); taken out again, their devices asked
in another genre and kept: Techno's and Djent's vamps (`funk-vamp`, `numetal-vamp`, `thrash-vamp`), Trance's lead
gliding (`chiptune-glide`), Disco opening on its drums alone (`openingAlone`, `ballad-piano-intro`) and Rock in more
reverb (`idm-space`, 4 to 2); a Rock soloist's pickups measured too
faint (0.12, five songs), and Pop's chords panned wide the same as the songs' in 22 of 24 songs, the measure deaf to a
pan, neither asked. Not askable by a genre's patch, as no choice of a genre's sets them: the drums' binding, the walks
into a section and a chord soloist's planing. Answered the same day: Pop's last chorus twice 6 to none, its
lastRepeat.songs raised to 75-75-60, and its sections' contrast 5 to none (one unsure), its dynamics.contrast raised
to 100, both retired; the flute's margin heard nowhere, its songs soloing on the rhythm part's banjo or guitar,
Celtic's soloists naming it, and asked again with the solo part alone (`soloists.rhythm` 0, 0.69); answered 6 to
none, one unsure, the margin kept for a flute too, and retired. The twenty-first round (8 November 2026) asks ten, each
device checked against every question asked before, its choice and its stages: Pop's and Metal's beat held
(`pop-groove-hold`, 1.00, `metal-groove-hold`, 1.05, grooveHold.held 100 against 50), Blues' chords looser
(`blues-loose`, 0.78, strictness.rules 20 against 50-90-80), Pop's melody resting a section more often (`pop-melody-rests`, 0.55, rests.melody 100
against 50), Metal's solo against none (`metal-solos`, 0.50, on the solo part alone), Pop's counter-melody against none
(`pop-counter-melody`, 0.28), Folk on percussion alone against the kit (`folk-percussion`, 0.64), Pop's phrases of four
different bars against its own (`pop-abcd`, 0.82) and a Jazz solo shared by two against one (`jazz-duel`, 0.32, the
solo part and the chords); Rock's fills at 100 against 65 measured too faint (0.03), and Ambient's drums against none
heard by the measure in its chords and bass rather than its drums, neither asked. Answered the same day:
`rock-uneven` heard worse, its notes' velocity jumping about twice as far (a bass's 8 to 14 of 127 note to note, the
evenness at its least three times the spread), and taken out, the songs' evenness kept, a smaller step not asked;
`pop-melody-rests` heard nothing at two songs' places, the question listening at every section, and since only
where the song rests its melody that the song without the device plays it in, three songs replaced. Added on 10
November 2026, a tenth: a Ballad's broken chords in a steady pulse against its part's own rhythm
(`ballad-broken-pulse`, 0.50, the stage against none), at the sections its piano or guitar plays one in and no solo
part over it. Answered the same day: Pop's beat held, Blues' looser chords and the Ballad's pulse, each with 6 to
none, applied and retired: Pop's grooveHold.held 100, Blues' strictness.rules 20, `BrokenPulse` kept; the other
six and `pop-melody-rests`'s three new songs not yet answered. `pop-counter-melody` taken out unanswered: in three
of its six songs the counter-melody was not among the parts heard to differ, the melody making room for it changing
more; at the sections whose melody it leaves as it was, 0.17, and still the melody or a solo heard there, its counter
too quiet beside the band to ask about as it is. Added on 13 November 2026, two: IDM's groove mutating as the song's and its sections'
choice, its mutating sections' bars editing far oftener, against the thin rate it had in every section
(`idm-mutation`), and Techno's the same way against its rate kept on 5 November (`techno-mutation-shape`), each at the
sections that edit (see *A groove's mutation as a song's and a section's*). Answered by 16 November 2026, none
preferring the song without: Metal's solo (6 to none), IDM's and Techno's mutation (5 to none, one unsure each) kept;
Pop's melody resting (5 to none on its current songs, 10 to none with its replaced ones') raised, rests.melody 100;
Metal's beat held (3 to none, three unsure) given grooveHold.held 100 as Pop's, its unsure songs those whose riff,
rhythm guitar or bass the hold changed most, which leans every part's rhythm layers, the question naming the drums alone; Folk on percussion (6 to none) raised,
drumSetup.percussion 35-45-45 from 20-25-25; Pop's ABCD (6 to none) given Pop, phraseScheme.abcd 0-40-60; a Jazz duel
(5 to none, one unsure) raised, soloCount.two 20-35-50 from 10-20-30; the round retired. The twenty-second round (16
November 2026) asks four of the broken chords' built devices, each the stage against none, at the sections its part
plays the device in and no solo part over it: the steady pulse on Pop's piano (`pop-broken-pulse`, 0.56) and Lyrical's
guitar (`lyrical-broken-pulse`, 0.69), and a figure's slots on Lyrical's guitar (`lyrical-slots`, 0.40) and a Ballad's
piano and guitar (`ballad-slots`, 0.33), the slots' sections whose chords are all one size alike with and without
and not heard from. Answered by 17 November 2026, each 6 to none and kept, `BrokenPulse` and `ArpeggioSlots` as built:
`ballad-slots` on its songs written again with the broken chord kept within its part's range (`08166470`), redeployed
before it was answered. The twenty-third round (17 November 2026) asks eight not asked before, each an
instrument alone against its pool without it but the last: the timpani as Dungeon synth's and Orchestral's bass
(`dungeon-timpani`, 0.85, `orchestral-timpani`, 0.76), the organ as Jazz's and Soul's bass (`jazz-organ-bass`, 0.46,
`soul-organ-bass`, 0.29), the church organ on Dark jazz's pad (`darkjazz-church-pad`, 0.38), a music box or a kalimba
on IDM's riff (`idm-musicbox-riff`, 0.54), Chiptune's chords on the saw against the square (`chiptune-saw-chords`,
0.75), and a Bluegrass break on the tune against every break its own (`bluegrass-tune-break`, 0.63, solos.own 100),
`folk-tune`'s question on the reworked preset; Black metal's church organ pad measured too faint to ask (0.14), under
its guitars. Left unmeasured, each wanting a device of its own: a trill's neighbour a step (few places, harmonic minor's and the
Phrygian dominant's wide steps alone) and the broken chords' close or open voicing; the two guitars on one driven sound
settled by the double tracking, and a spread voicing's top slot measured too faint to ask (18 November 2026, a switch
filling the slots past a chord's notes with its voicing's octaves, built and reverted: 2 of 24 Ballad songs differing,
0.05, 10 of 24 Lyrical, 0.13), as a spread voicing seldom has fewer notes than its figure's slots. Answered by 18 November 2026: the timpani,
the organ basses, Dark jazz's church organ, IDM's music box and the Bluegrass tune break each 6 to none and kept as
they are; Chiptune's saw chords heard worse, 6 to none, and taken out, its chords on the square alone, by the owner's
ear for their fast arpeggios on it rather than the saw itself. The twenty-fourth round (19 November 2026) asks Chiptune's
other parts, each an instrument alone against its pool without it: the saw on the riff (`chiptune-saw-riff`, 0.21) and
on the solo (`chiptune-saw-solo`, 0.30), each against the square, Synth Bass 1 on the bass (`chiptune-synth-bass`,
0.27) and the calliope on the melody (`chiptune-calliope`, 0.37); the saw on the counter-melody measured too faint to
ask (0.14). Answered by 22 November 2026, each kept as it is: the saw on the riff 5 to none (one the same), on the
solo 6 to none, Synth Bass 1 6 to none and the calliope 6 to none. The twenty-fifth round (22 November 2026) asked ten of the queue, answered by 29 November 2026: Rock's
drums moved by a section's energy (`rock-ride-chorus`), the club presets' quieter sections switching the tune's sound
(`club-breakdown-lead`), Celtic's lilt (`celtic-jig-lilt`), Orchestral's waltz (`orchestral-waltz`), the rootless voicing
(`jazz-rootless`), the bass walking under a solo (`country-solo-walk`), Dub's riddim (`dub-riddim`), the cáscara
(`latin-cascara`) and the modal shuttle (`celtic-modal-shuttle`), each 6 to none and kept as built; the Power ballad's
suspension (`ballad-suspension`) 2 to none, four unsure, kept and put back on the queue's end to be heard again. The
twenty-sixth round (29 November 2026), answered by 2 December 2026: a Trance build's stutter and its kick-out
(`trance-build-stutter`, `trance-build-kickout`), the 16-bit game's channel echo (`fmgame-channel-echo`), Jazz metal's
closing cycle and its voice in unison (`jazzmetal-closing-cycle`, `jazzmetal-voice-unison`) and the dembow
(`latin-dembow`), each 6 to none, and the double skank (`reggae-double-skank`) 9 to none, each kept as built; the
deceptive cadence (`chamber-deceptive-cadence`) unanswered and the suspension unanswered again, kept by the owner's
word that a fine harmonic difference they cannot tell apart is a yes (2 December 2026); four to the bar
(`soul-four-to-the-bar`) unanswered, its first song's chords heard broken rather than pumped, fixed (f8128c47) and
asked again. The twenty-seventh round (2 December 2026), answered by 6 December 2026: four to the bar
(`soul-four-to-the-bar`), Medieval's drone (`medieval-drone`), the cadential six-four (`chamber-six-four`), Country's
walk-up (`country-walkup`), Orchestral's pizzicato (`orchestral-pizzicato`) and Techno's gate by its course
(`techno-gate-course`), each 6 to none, the strum (`pop-strum`) and the solo's backgrounds (`jazz-backgrounds`) 5 to
none, each kept as built. The walk-up checked closer at the owner's word, that a walk stops sounding as one where other
rhythmic devices meet it: two of its six songs walked into a change the band pushed an eighth early, the walk's last
note cut under the pushed root, which now no walk-up leads into (`Pushes.Changes`), Country's changes walked into 2.8% to
2.7%, Bluegrass's 4.7% to 3.6%. The Power ballad's octave up (`ballad-octave`) 3 to none, three the same: its song
without the device sang the last chorus in octaves, the raised line's top in both (seeds 2 and L), and in its third song
the raised return was a verse, no chorus; asked again with the melody in octaves in neither and from a raised chorus
alone. Trap's triplet flow (`trap-triplet-flow`) 3 to none, two the same, one unsure: two of its songs sang every section
in triplets already, a section's feel changed, a bar of triplets nothing heard apart; the flow now drawn only in a
straight feel (Trap's sections with a bar in triplets 36% to 23%, Hip-hop's 26% to 17%, the genres' chances as they
are), and asked again. The twenty-eighth round (6 December 2026), answered the same day: Trap's
hi-hat rolls (`trap-hat-rolls`), Hip-hop's loop (`hiphop-loop`), Medieval's fourths (`medieval-fourths`), Fusion's own
Lydian (`fusion-lydian`) and Metal's fills over a double kick (`metal-fill-double-kick`), each 6 to none, Post-rock's
measured tremolo (`postrock-measured-tremolo`) 5 to none, one the same, Trance's intro over the whole first section
(`trance-intro-section`) accepted, and the Power ballad's octave up (`ballad-octave`) accepted once heard at its
place (its first song closes on two choruses, and the second-last was listened past), each kept as built. Symphonic metal's soloists together
(`symphonic-solo-together`) taken off as asked twice: the shared solo kept on 19 October (#136), and its text wrongly
had the two play each its own line, as no song does (together is one line, in unison or a third or sixth apart).
Trap's triplet flow (`trap-triplet-flow`) heard alike in its first three songs: its songs differ there, but Trap's melody
is mixed at 30 under drums at 90 and bass at 80, and the triplets heard in both of the first song were its hi-hat
rolls'; asked again with the melody at 70 in both. The twenty-ninth round (6 December 2026), answered by 7 December 2026: Trap's
triplet flow (`trap-triplet-flow`), its melody at 70 in both, 5 to none, one unsure, kept as built; the unsure song's
place (seed 5) a bar of three triplets on one beat, the flow heard in the next section's bar instead. The thirtieth round
(7 December 2026), answered by 7 December 2026: the strum's pattern drawn per section in Pop, Celtic's, Rock's and the
Blues' strum, Funk's 16th scratch, the Blues' bass walking up and Post-rock's feel turning with its course, each kept
as built, 6 to none but the scratch, 5 to none and one unsure (seed P). The thirty-first round (7 December 2026),
answered by 7 December 2026: Jazz metal's 13/8, its scale of both sevenths and a Rock section's drum roles moving by
its energy, each kept as built, 6 to none.
The thirty-second round (8 December 2026), which of a band's ways makes Hip-hop and Trap "too musical" (*Rap as a
beat*), put at the queue's head on the owner's word: Hip-hop's every verse without a tune (`hiphop-no-tune`, 0.35), its
chords bare triads and fifths (`hiphop-bare-chords`, 0.66), its melody without horns, their expression and solos
(`hiphop-plain-leads`, 0.40), and Trap's chords bare (`trap-bare-chords`, 0.57); not asked, either genre's pad, held
quietly under the band and measured faint (0.05 to 0.07), nor Hip-hop's other extra parts, whose leaving out redrew
the parts' instruments, a song's difference then its chords' sound or its bass's rather than a layer gone. With them,
six of ten devices a genre names that no question had asked, found by setting every choice in `genres.json` against
every patch the questions ever laid: Punk's d-beat (`punk-dbeat`, 0.09, faint, the kick and snare alone moving),
Trap's 808 gliding (`trap-808-glide`, 0.12), Surf's Phrygian dominant and double harmonic scales
(`surf-eastern-scales`, 0.90), Celtic's slip jig in 9/8 (`celtic-slip-jig`, 1.82), Trap's two-chord loops
(`trap-two-chords`, 0.40) and Metal's aeolian climb (`metal-aeolian-climb`, 0.72); the other four wait for the
thirty-third: Soul's fifties and circle (`soul-fifties-circle`, 0.69), Country's train beat (`country-train-beat`,
0.19), Thrash's reverse gallop (`thrash-reverse-gallop`, 0.59) and Surf's toms keeping time (`surf-tom-time`, 0.28).
Left for a later round: Trance's hook moved along the scale, Jazz's Charleston comp and its snare comping. Answered
by 12 December 2026, every question accepted on the owner's word, those answered on the page all for the side heard
with (Hip-hop's three 6 to none; Trap's 808 glide, its two-chord loops 1 to none, Surf's scales 2 to none): Hip-hop's
verses all without a tune, its chords and Trap's bare triads and fifths and Hip-hop's leads plain, each its patch as
heard laid in the presets; the six devices kept as built.
The thirty-third round (12 December 2026), the four left with Surf's tremolo carried through and IDM's loop and hook
(`surf-tremolo-through`, `idm-loop`, `idm-hook`), answered by 12 December 2026, every question accepted on the owner's
word, those answered on the page all for the side heard with (`idm-loop` and `surf-tom-time` 5 to none,
`thrash-reverse-gallop` 4, `country-train-beat` 3, `soul-fifties-circle` and `surf-tremolo-through` 1, `idm-hook`
none): every device kept as built, the queue empty.

**Settled by listening**, so that no plan or review asks again unless the code it heard has changed:

- **Kept** (the device as built, its amounts in the presets): every question of 8 to 16 October 2026 not named below,
  among them the clave, stop time, ghosts, pushes, the drums' marks, louder forms, ornaments, the pocket, the solo's
  answers, doubling, figures, the echo, arpeggios, the breakdown, the riff intro, the twin solo and its lead up the neck,
  the riff's hook, riser, rudiments, phrase lengths, short bars, held tones and let ring, calm sections, call and
  response, the big ending, ensemble hits, bass on the kick, the waltz, the drone, imitation (now bent to the melody),
  the mood's spans of Synthwave, Drum and bass and Thrash, and the stepping-down bass of Cinematic piano and the
  Power ballad; and of 18 October, Latin's tumbao varied (two songs answered), Trance's stripped ending, Dark jazz's
  inner line, Funk's wah, Black metal's key changes and Pop's ornaments; and of the sixth round (18 October), the mood's ends
  heard in Trap (`trap-ends`, its darkest preferred) and in Black metal given its brightest (`blackmetal-bright`, kept
  though its chromatic and broken-chord devices still sound haunting in major: the genre leans dark, its brightest
  the owner's to give), so that the mood's sound by darkness is not built, and the soloist's ghosts (`solo-ghosts`); and of the eighth round (19 October), Metal's fast vibrato a step wide
  (5 to 1, its one song answered without a clean guitar's melody, so that a broad, a fast or a two steps' vibrato is
  now shaken only on a sound that sustains, never a clean or an acoustic guitar's, the acoustic's never a step wide),
  the strings' vibrato sung soon (4 to none, one the same, one unsure) and a drummer's stickings (#341, 5 to 1); and
  of the fifth round of 22 October's review (26 October 2026), Post-rock's tremolo (`postrock-tremolo`, 6 to none) and
  its louder sections' guitars driven (`postrock-heavy`, 6 to none), Metal's rhythm guitar doubling the riff in unison
  (`metal-rhythm-unison`, 6 to none), Black metal's lines plain and later tremolo-picked (`blackmetal-tremolo`, 10 to
  none, its two "same" on songs before the riff's tremolo figure was folded into the picking, every current song's
  with) and Bluegrass's banjo roll (`bluegrass-roll`, 6 to 2, both without on songs before the ending's final chord was
  struck once); and of its sixth round (26 October 2026), Cinematic piano's double stop under the tune
  (`piano-double-stops`, 9 to none, four the same, heard with the melody alone, the left hand's chords under it in the
  band), Trance's energy following its intensity (`trance-fierce` 11 to 1, `trance-calm` 8 to none) and Post-rock's
  build into a louder appearance (`postrock-build`, 8 to 2, drawn only where it picks two steps faster); and of its
  seventh round (27 October 2026), a song's energy following its intensity as the songs have it, in Pop and Metal at
  the fiercest and the calmest (`pop-fierce`, `pop-calm`, `metal-fierce`, `metal-calm`, 6 to none each), and Jazz's
  darker tone (`jazz-tone`, 4 to none, two the same); and of its eighth round (27 and 28 October 2026), the metal
  family's rhythm part an octave down (`metal-rhythm-low`, 5 to 1 with its chords full, and 5 to 1 again in power
  chords alone) and Djent's guitars and bass tuned down (`djent-tuning`, 6 to none at B, and 6 to none again drawn from
  E to an octave down); and of its ninth round (29 October 2026), Funk's rhythm guitar open on the clean guitar, its dead
  notes muted (`funk-guitar`, 6 to none), a Funk bass slapping its accents (`funk-slap`, 5 to none, one unsure on a
  song whose bass swelled into its notes, its attack lost, a bass never swelling since) and Cinematic piano's tempo at a
  phrase's edges (`film-rubato`, 6 to none); and of its tenth round (1 November 2026), a heavy section heard as it is and then coming back
  louder turned: Post-rock's guitars driven at the return (`postrock-heavy-return`, 6 to none) and Cinematic piano's
  held strings bowed in tremolo (`film-bowed`, 5 to none, one the same); and of its eleventh round (2 November 2026),
  Doom tuned down to C (`doom-tuning`), Jazz's walking bass (`jazz-walk`) and Rock's I–♭VII–IV–I (`rock-loop`), each 6
  to none; and of its twelfth round (5 November 2026), the cadenza, its last chord held (`film-cadenza`), Pop's axis
  (`pop-axis`), Trance's axis in minor (`trance-minor-axis`) and Surf's Andalusian cadence (`surf-andalusian`), each 6 to
  none; and of its thirteenth round (5 November 2026), Orchestral's drum marks at its amounts
  (`orchestral-marks`), Funk's riff landing on a chord (`funk-riff-chord`), Disco's run (`disco-run`), a Jazz solo's
  landing (`jazz-landing`) and its own line (`jazz-solo-own`), Rock's switches (`rock-switch`), Soul's shuffled 8ths
  (`soul-shuffle`) and Chiptune's glide (`chiptune-glide`), each 6 to none, and Techno's mutating groove
  (`techno-mutation`, 5 to none, one the same); and of the sixteenth round (7 November 2026), the chords on the lead's
  clean guitar beside it (`surf-two-guitars`, 5 to none, `postrock-two-guitars`), a calm section's lead turned clean
  (`doom-calm-lead`), Rock's organ solo (`rock-organ-solo`), Orchestral's lift over a phrase (`orchestral-swell`) and
  Funk's vamps (`funk-vamp`), each 6 to none but the first; and of the seventeenth round (7 November 2026), a soloist's
  margin over the band (`rock-solo-margin`), a wild song's heavier swing (`hiphop-wild-swing`, 5 to none) and Symphonic
  metal's and Dungeon synth's darker mood (`symphonic-darker`, `dungeon-darker`), each 6 to none but the second; and
  of the eighteenth round (7 November 2026), Rock's shuffle (`rock-shuffle`), Rock's lean to the ♭VII
  (`rock-flat-seven`) and Metal's to the ♭VI (`metal-flat-six`), each 6 to none; and of the nineteenth round (8
  November 2026), Djent's 13/16 (`djent-thirteen`), a wild Rock song's odd meters (`rock-odd-meter`) and Metal's
  harmonic minor (`metal-harmonic-minor`), each heard better 6 to none and raised; and of the twentieth (8 November
  2026), Pop's last chorus twice (`pop-last-twice`, 6 to none) and its sections' contrast (`pop-more-contrast`, 5 to
  none), each raised, and a flute soloist's margin (`celtic-flute-margin`, 6 to none, one unsure); and of the
  twenty-first (10 November 2026), Pop's beat held (`pop-groove-hold`), Blues' chords looser (`blues-loose`) and a
  broken chord's steady pulse (`ballad-broken-pulse`), each 6 to none; and its others (16 November 2026), Metal's
  solo (`metal-solos`), IDM's and Techno's mutation (`idm-mutation`, `techno-mutation-shape`) kept, and Pop's melody
  resting (`pop-melody-rests`), Metal's beat held (`metal-groove-hold`), Folk on percussion (`folk-percussion`), Pop's
  ABCD (`pop-abcd`) and a Jazz duel (`jazz-duel`) given or raised; and of the twenty-second (16 November 2026), the
  broken chord's steady pulse on Pop's piano and Lyrical's guitar (`pop-broken-pulse`, `lyrical-broken-pulse`) and a
  figure's slots on Lyrical's guitar and a Ballad's piano and guitar (`lyrical-slots`, `ballad-slots`), each 6 to none; and of the
  twenty-third (17 November 2026), the timpani as Dungeon synth's and Orchestral's bass, the organ as Jazz's and
  Soul's, Dark jazz's church organ pad, IDM's music box riff and a Bluegrass break on the tune (`dungeon-timpani`,
  `orchestral-timpani`, `jazz-organ-bass`, `soul-organ-bass`, `darkjazz-church-pad`, `idm-musicbox-riff`,
  `bluegrass-tune-break`), each 6 to none; and of the twenty-fourth (19 November 2026), Chiptune's saw on the riff and
  the solo, Synth Bass 1 and the calliope (`chiptune-saw-riff`, `chiptune-saw-solo`, `chiptune-synth-bass`,
  `chiptune-calliope`), each 6 to none but the first, 5 to none; and of the twenty-fifth (29 November 2026), a section's
  drums and instruments moved by its energy in Rock and the club presets (`rock-ride-chorus`, `club-breakdown-lead`),
  Celtic's lilt and Orchestral's waltz (`celtic-jig-lilt`, `orchestral-waltz`), the rootless voicing (`jazz-rootless`),
  the walk under a solo (`country-solo-walk`), the riddim (`dub-riddim`), the cáscara (`latin-cascara`) and the modal
  shuttle (`celtic-modal-shuttle`), each 6 to none; and of the twenty-sixth (2 December 2026), a Trance build's stutter
  and kick-out (`trance-build-stutter`, `trance-build-kickout`), the channel echo (`fmgame-channel-echo`), Jazz metal's
  closing cycle and voice in unison (`jazzmetal-closing-cycle`, `jazzmetal-voice-unison`), the dembow (`latin-dembow`)
  and the double skank (`reggae-double-skank`), each 6 to none or more, and the deceptive cadence and the suspension
  (`chamber-deceptive-cadence`, `ballad-suspension`) kept unanswered, by the owner's word that a fine harmonic
  difference they cannot hear is a yes; and of the twenty-seventh (6 December 2026), four to the bar, the strum, Medieval's
  drone, the cadential six-four, the walk-up, the solo's backgrounds, Orchestral's pizzicato and Techno's gate by its
  course (`soul-four-to-the-bar`, `pop-strum`, `medieval-drone`, `chamber-six-four`, `country-walkup`,
  `jazz-backgrounds`, `orchestral-pizzicato`, `techno-gate-course`), each 6 to none or 5 to none; and of the
  twenty-eighth (6 December 2026), the Power ballad's octave up, Trap's hi-hat rolls, Hip-hop's loop, Trance's intro over
  the whole first section, Medieval's fourths, Fusion's own Lydian, Metal's fills over a double kick and Post-rock's
  measured tremolo (`ballad-octave`, `trap-hat-rolls`, `hiphop-loop`, `trance-intro-section`, `medieval-fourths`,
  `fusion-lydian`, `metal-fill-double-kick`, `postrock-measured-tremolo`), each 6 to none, 5 to none or accepted; and of the
  twenty-ninth (7 December 2026), Trap's triplet flow (`trap-triplet-flow`), 5 to none, its melody heard at 70; and of the
  thirtieth (7 December 2026), the strum drawn per section, Celtic's, Rock's and the Blues' strum, Funk's scratch, the
  Blues' walk-up and Post-rock's feel by its course (`pop-strum-drawn`, `celtic-strum`, `rock-strum`, `blues-strum`,
  `funk-scratch`, `blues-walkup`, `postrock-feel-course`), each 6 to none or 5 to none; and of the thirty-first
  (7 December 2026), Jazz metal's 13/8 and its scale of both sevenths and a Rock section's drum roles by its energy
  (`jazzmetal-13-8`, `jazzmetal-both-sevenths`, `rock-drum-roles`), each 6 to none; and of the thirty-second
  (12 December 2026, on the owner's word), Punk's d-beat, Trap's 808 glide and its two-chord loops, Surf's eastern
  scales, Celtic's slip jig and Metal's aeolian climb (`punk-dbeat`, `trap-808-glide`, `trap-two-chords`,
  `surf-eastern-scales`, `celtic-slip-jig`, `metal-aeolian-climb`); and of the thirty-third (12 December 2026, on the
  owner's word), Soul's fifties and circle, Country's train beat, Thrash's reverse gallop, Surf's toms keeping time and
  its tremolo carried through its rests, and IDM's loop and hook (`soul-fifties-circle`, `country-train-beat`,
  `thrash-reverse-gallop`, `surf-tom-time`, `surf-tremolo-through`, `idm-loop`, `idm-hook`).
- **Taken out or lowered:** Chiptune's chords on the saw (`chiptune-saw-chords`, 0 to 6, 18 November 2026), Disco's pump, Metal's turnaround, Trap's reharmonised last hook, Funk's swung 16ths and
  Folk's (their swing the songs' own, an 8ths' shuffle above about 107), Fusion's AABA, Ambient's swing,
  the riff's twin a third over a lowered riff (now an octave up), Techno's rolling 16ths bass (its offbeat figure
  alone), the songs' double time halved (a scramble), Doom's blues scale reduced, Rock's key lift halved, the melody's
  inversion, the pinch's squeal; and of 18 October, Celtic's harmonica solo, and by the owner's ear the wah of the metal
  genres and of the acoustic guitars, and Djent's snare rolled into a drop (`drop.rolls`, Nu metal's kept); and of
  12 December 2026 (*Rap as a beat*), Hip-hop's verses with a tune (`voice.verses` 60-70-70 to 100,
  `hiphop-no-tune`), its sevenths, ninths, add9s and shells and Trap's sevenths and suspensions (triads and power
  chords alone, `hiphop-bare-chords`, `trap-bare-chords`), and Hip-hop's saxophones and muted trumpet, its vibrato,
  swell and chorus and its solos (`hiphop-plain-leads`), 6 to none or on the owner's word.
- **Let go of, not told apart or too faint to ask** (as they are): Djent's polymeter frames, `pop-melody-chords`,
  `trance-raise`, `pop-eighths`, IDM's 64th rolls (0.05 again on 23 October 2026, kept to be asked, a device of few
  places), Dark jazz's and Black metal's darker moods
  (`darkjazz-dark`, `blackmetal-minor`), and Trance's and Trap's mood ends, unheard while a mood leaned only a genre's
  own pool (since built: the chords' degrees by darkness and a mood past a genre's span, heard in the sixth round);
  and of 19 October, measured too faint to ask: a blues soloist's bends (0.08), Celtic's vibrato (0.10, in 17 of 24
  songs its soloists' alone), the articulation variants (#77, 0.10), and the two-step and the boom played loosely
  (0.03, 0.08), so that a switch for the figures' strictness is not built; and of the ninth round (21 October), not
  told apart, a solo's run landing on the change (`solo-landing`, 0.28), and a melody's later bar on its first's rhythm
  (`melody-sequence`, 0.20), the bars of a letter sharing their rhythm already, each asked again and kept 6 to none
  (`jazz-landing`, `pop-sequence`, 5 November 2026).
- **Decided by genre judgment, not heard** (the seventh round, retired 19 October 2026, side B taken): Dark jazz's
  8ths swung, never its 16ths (#345); Jazz's bass in two now and then, 25-20-10, the plainer the likelier (#343);
  House's offbeat bass, 15-30-40, Techno's pump leaning wild (#350); Psytrance's texture built and thinned, steadier
  than Trance's (#380); Punk in square fours, six bars and a short bar at its wild end alone (#386); Cinematic
  piano's octaves at 20-30-40 (#393); the 16-bit game's bass in 16ths, 25-30-35 (#400); a section's home on the
  tonic and its relative at the plain end, IV and V leaned in by the progression facet, the plainest songs' V never,
  and Pop's IV and V at its middle halved (#107); the mix's closing leaned off an ending on a hit, a button, a stop or
  a big ending, by odds of 8 (#95). And of the *Listening* backlog, judged on 19 October: a fill into a quieter
  section, as a chorus's into a verse, its landing leaned by the energy already; the fade-outs, the whole mix fading
  together, no drums first and no tag; harmonic rhythm by its length in seconds, not leaned, each preset's rate its own
  and a fast genre's quick changes its convention; key changes, by the presets, a drawn song's two near the wild end
  as meant; 6/8 counted in quarters, a drawn song's dotted quarter at 60-117 its convention; the polymeter's snare on
  the cells, Djent's backbeat pinned (80-80-60) keeping it on 2 and 4 in most of its sections; trading with the drums,
  the band laying out as a jazz band trading fours does; Trance's strong effects stacked, its sound; double-tracking,
  the riff, rhythm and chords doubled to the sides, the lead and the bass single; the drum pieces, a kit drawing one
  snare and a clap beside; a drum struck once, a fill's or a landing's alone, any other joining a groove.
- **Tied and kept as they are:** Pop's held tones, Classical's cadence, the jazz ride, Pop's instrument switches,
  Black metal's two endings, Bossa nova's root and fifth (`bossa-root-fifth`, taken out on 11 October, back at
  30-50-50 since the 14 October retune, tied in the sixth round, at 50-50-40 since the 19 October conventions).

### The song and its sections

- **How plain by default:** drawn songs centred at 0.5 (`Unconventionality.BaseCentre`), 5% plain in every convention
  (`ConventionalityLevelsReportTest`): too adventurous for songs of no genre? Decides a centre of 0.375, or not.
- **The forms:** verses and choruses heard as such, the chorus lifting; sections of 80 bars at the median; an intro or
  outro of its own material (a third and a seventh of middling songs) the same song; a last chorus twice (17%). Decides
  the forms' weights and the last repeat's chance (Pop's raised, `pop-last-twice`).
- **The sections' energy:** quieter sections heard as sections, louder ones lifting; a last appearance 0.10 louder
  than the first. Decides the energy's contrast (Pop's raised to 100, `pop-more-contrast`).
- **Rests, entries and textures:** breakdowns and melody-less sections as arrangement or parts gone missing; parts held
  back at the start (15-18%); one part alone (`orchestral-alone` heard better, 12 October 2026) or parts dropping out, leaned to the quieter sections (`TextureTest`).
  Decides the textures' weights and their lean (the opening alone kept, `ballad-piano-intro`).
- **Tempo:** 13/16 too busy? Decides the odd meters' weights (`djent-thirteen`, raised).
- **The Composition and Parts panels:** a song made again with changed settings sounding moved rather than jumped; the pad in 80% of
  songs, the counter-melody in 60%, the drums in 95%. Decides the parts' chances.

### Harmony and lines

- **The section modes:** a mode change prepared by its cadence; the parallel and harmonic minor heard (seeds 196, 10,
  36, 171). Decides the modes' weights (`metal-harmonic-minor`, Metal's raised).
- **Phrases:** question and answer, varied repeats (A′ at 0.25 in a middling form, none in the plainest and every one in the wildest, `PhraseSchemes.VariedRepeatChance`), the melody's
  leaps at a phrase's start (a third), the sequences rising with the phrase. Decides their chances.
- **The walks into a section:** the melody at 15% of changes, the bass at half of the runs. Decides their chances.
- **Double stops and the riff's chords:** the melody's on a chord instrument's downbeats in a quarter of sections.
  Decides their chance.

### Solos

- **Runs and phrases:** a player's or a scale exercise; cells of five or seven; the intensity's arc; pauses in 17-20%
  of segments; 2.1 notes a beat at the middle. Decides the runs' cells and the solo's density.
- **Expression** (*Bends and vibrato*, built): bends landing in about 90 ms or in time; a vibrato waiting a quarter of
  its held note, in its cycles, a guitar's 1-3 and a bowed string's, a voice's or a flute's ½-1½, on a note long enough
  to hear it; the genres' solo bends and widths. Decides their timings and the genres' amounts.
- **Loudness:** a soloist 0.06 of velocity over the band's loudest part, a flute too? Decides the margin (kept, `rock-solo-margin`; a flute's, `celtic-flute-margin`, the twentieth round).
- **Chords in solos:** 41% of a chord soloist's held notes stacked, planing 17% at the middle and 59% wild. Decides
  their rates.
- **Drum solos:** stickings round the kit (`stickings`, the eighth round); a crash with the kick in 23% of segments.
  Decides the drum solo's gestures.

### Drums and groove

- **The drums:** the percussion songs; the wild end's kick or snare in a role not theirs; bound drums at 0.15.
  Decides the roles' wild weights and the binding chance.
- **The fills:** wild songs' 1.8 times the tuplets; three runs in ten at quarters or slower. Decides aiming a run's
  finest rank at the tempo's finest.
- **Repeated cycles** replaying their accents: mechanical? Decides a fresh loudness draw over them. Not asked: a
  repeated cycle takes its note's values whole (`PatternGenerator`, the note values generator), so that a fresh draw of
  its velocity is a mechanism of its own, from a stream of its own, to be planned before it can be switched off and
  asked.
- **Swing and panning:** a triplet's swing at 16ths; wild tuplets swung; the chords' pan. Decides the swing's amounts
  and the pans.

### Sound

- **The velocity:** the bass's and the chords' evenness; bar layers adding 3 to 5. Decides the layers' spread (Rock's
  at its least heard worse, `rock-uneven`, the songs' kept).
- **The effects:** 1.9 gentle kinds a song at the middle, a strong one in 25% (`ExpressionTest.Report`); a vibrato on
  the line notes long enough to hear it alone, 3% of the corpus's, Orchestral's and Chamber's 8-9%, Rock's and Metal's
  2% (`GenreDevicesReportTest`, 19 October 2026). Decides the song's weights, and whether the parts' vibratos are rare.
- **Slides:** 44% of the pitch shapes, as before the bends were timed in seconds (19 October 2026). Decides their rate
  (a lead's glide kept, `chiptune-glide`).
- **The instruments added in October 2026** (about 4% of parts): any too loud or strange in either soundfont? Decides
  their weights and traits.
- **The riser into a drop:** a soundfont's sample shorter or longer than the bar. Decides starting it later.
- **The filter:** wobble, squelch and opening, Techno 11%, Trance 28%, Dnb 26% (`FilterTest.Report`); a General MIDI
  synth bass wobbling thin? Decides its depth and resonance.
- **The dub echo, the insertion effect and the rooms** (`DubEchoTest`, `InsertionTest.Report`): echoes as notes thin,
  the wah's and phaser's settings, the rooms wet enough? Decides the GS delay and the effects' settings (a deeper
  reverb kept, `idm-space`).

### Genres

- **The presets against their sentences** (`GenrePresetsReportTest`, `GenreDevicesReportTest`,
  `GenreIdiomsReportTest`): Pop's and Metal's beat without groove hold; Jazz's ride's time figure; Latin's and
  Metal's solos (66%, 91%); Blues' twelve bars loose enough. Decides each preset's choices.
- **The presets made in October 2026:** Orchestral's and Pop's crescendos; Funk's, Techno's, House's and Djent's vamps
  (30-66% of sections; the vamp kept in Funk, Nu metal and Thrash); Djent 70% polymetric; Nu metal's loud sections driven (97%); Medieval's and Dungeon synth's
  drums marking the form. Decides each preset's choices.
- **The dark presets' mood** (`MoodReportTest`): still happy? Decides their degrees leaned (`rootDegree`)
  (Symphonic metal's and Dungeon synth's moods moved darker, `symphonic-darker`, `dungeon-darker`).
- **Rock's and Metal's degrees** (`RockAndMetalReportTest`): Rock's ♭VII–I in 45% of sections, Metal's ♭VI in 19% of its
  chords (a rock song's I–♭VII–IV loop decided by convention, *Genre conventions*; kept, `rock-flat-seven`, `metal-flat-six`).
- **Rock and metal against their bands** (`RockAndMetalReportTest`): the shuffle (kept, `rock-shuffle`; the organ's solos heard, `rock-organ-solo`; Metal's clean
  quiet sections settled, calm sections kept). Decides the presets' weights.
- **The wild ends** (`EveryPreset_ChoicesByEnd`): the wildest Rock 34% in 4/4, the wildest Jazz 56% swung; a wild
  song's homes plainer than its chords. Decides raising the experimental shapes' amounts
  (`rock-odd-meter`, Rock's odd meters raised).
- **How the wild end swings:** as often as a middling song (`Groove.Generate`). Decides a heavier swing at the wild end
  (built, `Groove.FeelLean`, `hiphop-wild-swing`).

## Listening data

A song's version (`VERSION`, `SongsVersion`) is stored with every analytics event about a song, with its settings
(`SongSettings`) and its rating; the dashboard shows the listening and the ratings by version and by fifths of how
plain or wild the songs are.

- **The ratings report** (P2, once the dashboard shows a few hundred songs rated in one version): an export of a
  version's ratings and time listened (seed, rating, seconds), behind the dashboard's token, and an explicit report
  test that reads it, keeps the seeds of the build's own version, generates them again with the trace and holds the
  ratings against its values (`StateTraceEntry.Value`): which endings, intros, drum setups, modes, tempos, energies or
  improvisations are liked or skipped, with their counts, so that a small sample shows itself. Measured by: ratings
  per version, enough to tell two versions apart.

## Open work

Each item with its plan, and what it waits for.

### Track editor (the owner's ask of 14 December 2026)

"Map & edit" on the song page: the song as a map (sections, energy, chords, a cell per part and appearance, a
playhead), every decision shown as the song made it or overridden, set or taken again (another take of its draw), for
every appearance of a section or one, and the form edited (an appearance dropped, moved, or another added). The plan is
`plans/track-editor/plan.md`, its page `plans/track-editor/interaction.md` (binding), the facts and the research they
cite beside them; the owner's answers are in the plan, no question open. Phases, each a shippable slice:

| # | Phase | Needs | Steps |
|---|---|---|---|
| 0 | Keys: sections, energy steps, places and lines keyed by what they are; every song changes once, while no round is deployed. Built: (a) sections keyed by `SectionKey`, (b) energy steps, (c) places, (d) lines | — | 4-5 |
| 1a | Map. Built: the song's view (`SongViews`) answered as JSON behind `Editor` (`RMG_EDITOR`), the map (`map.js`: lane, energy, chords, grid, playhead, Play from here, keys) | 0 | 7-9 |
| 1b | Detail, part export. Built: the bar letters in the view, the detail view and its bar strip, Loop, the answers kept, Selected, the part export (`midi-filter.js`) | 1a | 4-6 |
| 2a | The form, and the edit pipeline. Built: the engine (`GivenForm`: the form drawn and its order, appearances by their identity, `PlaysLean`, `Intro`, `LastRepeat`, `Song.Edits`) and the request's `form`; the page's order (`order.js`: drop, move, another, put back, the intro and the last repeat off, Changes, Undo and Redo, one request builder); the edited songs (`FormEdits`, the suite on them with `RMG_CORPUS_EDITED=1`, 64 counted beside the 256), their suite at 0 and 20801000000 traced on 14 December: tests making their own songs unedited, one place rule exempted (a cycle's head out where a drop leaves fewer than three passes), a walk-up striking a missing third fixed; run on alternate days; an edited song kept and shared (the ✎ entry in So far, Back to your edited song, Save a copy, the link's `edits=`, an edited link opened, ratings off); the edited songs' fingerprint beside the songs' version (`VERSION`'s edited line, `/api/version`), named in `v=`, so that an edited link or ✎ entry after an update says its takes may sound different. | 0, 1b | 13-16 |
| 2b | First takes, sections kept. Built: the engine (`Take`, `SongTakes`: a section's or a part's streams in `SectionGenerator` drawn again through `TakeDomain`, the part's own by its tag, a part's take 0 its original kept, the section's plays never taken; a take of a section not played not applied) and the request's `takes`. A drums take changes the drums elsewhere in 24 of 64 songs and the pitched parts in its section in 19 (fills into the next section, the kit and percussion drawn for the song's coverage, pushes on the kick), which the page names. The page: the take line in Selected at a cell, a column head and a block (‹ Take n ›, ⚄ Another take ▾, Original, Keep the original, Remove), R, [ ], K and Delete, the badges, Changes' take rows, sections kept and Let the sections change / Keep the sections, the message naming the other places changed, the takes in the undo snapshots, the ✎ entry and the link (`takes.js`). Left: Plays differently since your other edits; R during a remake queued (each press replaces the remake on its way); F5's messages on setting the length and on moved intros and endings; a not-applied take's address in the server's answer (the page works out its own). A bass or riff take on a section that loops another's is heard, its lines the source's but its fills, turnarounds and expression its own (14 of 28 songs' bass, 7 of 9 riffs), so it stays applied; a riff's twin's take of a section is its riff's, as its bar patterns' and its take across the song are | 2a | 6-8 |
| RF | A part's rhythm and feel per section. Built: the engine's sets (`Set`, `SongSets`: a genre choice settable per section, `rhythm.<part>` as its difference from the genre's added at the part's section layer, the drums by their role there, the melody's busyness so moved, `feel.<part>` at the new `StateDepths.SectionTrack`, `figure.<player>` and `arpeggio.<part>` in place of the draw, every draw made all the same), the view's inherited rhythms and each appearance's chosen feels, figures and arpeggios, a set of a section not played not applied and a figure a rule plays otherwise overridden. The page: How it plays at a cell (Figure, Arpeggio, the rhythm sliders with worded ends and busyness, Feel), the Drums cell's All drums and role tabs, Set by you and the `●` badge, Changes' set rows, the sets in the undo, the edited entry and the link (`sets.js`). Left on the page: Arpeggio's "not heard with this figure" exact (the answer does not say which figures break chords), "not one of Rock's" (the view gives no genre pool), the claves' and the snare's comping figures, one-way settings as half sliders. Left for 3c (Every choice): `SetAt` required on every choice, its audit, `Peek` and its static test, the `Decide` verbs, composites (All drums is the page's), as three choice families landed in four places need no registry yet. RF's five unreported sets are recorded and told (3c) | 2b | 6-8 |
| FW | The editor in the whole window, scrolled both ways (the owner, 14 December 2026; `plans/track-editor/full-window.md`). Built: the editing view, `body.editing`, the map alone with its sticky header (← Song, name, time), `#edit` in the address, Back and Forward, a link with `#edit` opening the song in it; the lanes at a scale of their own (16 px a second, − Fit +, kept), scrolled across with sticky heads, the overview's window and a click on it, the playhead followed until the user scrolls, the detail 260 px, the inspector docked right at 1280. Left: the note canvases at a lower resolution on a very long song at 64 px/s | 2b | 2 |
| 2d | Every stream (engine). Built: every `SongStream` tagged (`SongTakes.TagOf`: Song, Plan, Section, Part, ByTrack), a take applied to the final seed of every song stream placed by a section, an appearance or a position (a line by the section it leads into, a hook intro or an entries window by its source), the plan never taken (the form, keys, tempos, energies, instruments, who solos, the mix's dips), the riff's twin by the riff; `TracePoints.TakenStream`, the locality rule; a section take redraws about 150 song-stream seeds a song, a drums take about 33. Left: Pinch's per-note draws untaken (a song stream by track, Song); whether a section solos is the plan's, for 2e's Who plays | 2b | 6-8 |
| 2f | One appearance. Built: the engine's one-appearance takes and sets (`Take.Appearance`, `Set.Appearance` by the section's ordinal and copy, on the wire too): the appearance's own winning there over every appearance's, its part's over its section's, a rhythm's setting replacing that setting alone, a take's number one draw for every appearance or one; an appearance with edits of its own made as a variant of its section (`SectionGenerator.For`: its streams and parts by its takes and sets, its harmony drawn afresh, the loop's head and source never written by a variant), the very section otherwise; an edit of an appearance not played not applied, by its appearance. A section take on a section's last appearance draws it again in 64 of 64 songs, a melody take in 57, the appearances before it keeping every onset and pitch but in the bar leading into it. Reach measured: a melody take on the first appearance moves the section's later appearances' pitches in 34 of 50 songs (the Realizer's register from what came before), their onsets in 3 (a device quoting the appearance's notes; the rests the next appearance draws by those it rested). The stages after assembly decide by variant (`SectionVariant`, `song.Variants`, `VariantAt`, `SectionAt`, `Stream(stream, variant)`, `SetsOf`; `SectionOf(id)` gone): figures, stop time and hits, pushes, ghosts, polymeters, broken pulses, pedals, inner lines and suspensions, call and response, fill feet and mutations drawn for an edited appearance by its own takes and sets, a loop quoting the section; a stream placed by an appearance or a position read by that appearance's takes; an appearance's overridden figure named by its appearance. A section take on a last appearance draws its stages' streams by it in 64 of 64 songs; the appearances before it move by a velocity, a length or the bar leading in in 20 of 64. The edited songs draw a take of one appearance of a section played more than once after their form edit (`FormEdits.DrawTake`), so that every rule meets a variant; a variant's trace is recorded apart, each entry naming its appearance (`StateTrace.VariantEntries`, `StateTraceEntry.Appearance`, `TracePoints.Variants`), and the tests read what an appearance plays (`CorpusSong.EntryAt`, `FiguresAt`, `PolymeterAt`); two appearances' takes of one part no longer refused as at one address. Left: the planned section energy per variant (3a); own edits carried through order changes (phase 4). Built on the page: the rows saying which edit plays where ("Take 4, this chorus only · every chorus: take 2, set aside here", "Take 2 · the 2nd chorus plays its own take 4"), Use in every chorus (one undo, disabled with its reason where another edit would play over it; the same notes at a section's first appearance, the same onsets at a later one, its pitches and velocities moving by what comes before it), "varies: n of the N choruses it plays in play …", Changes listing a section's every-appearance edits before each appearance's own; the view shows each appearance as it plays (`SongViews` reading a variant's entries), the switch "Every chorus · This chorus (2nd of 3)" under the breadcrumbs with its key A, remembered per selection and cleared for a new song, governing every die, row and Remove, the name and the outline following it, an appearance's own badge boxed, its take listed not applied where its appearance no longer plays | 2d, RF | 3-5 |
| 2c | Hearing takes. Built: the bar-pattern take (`Take.Letter`: a part's bar pattern in a section by its letter, its bar seeds drawn again in every appearance, nested under the part's or section's take; not applied, by section, part and letter, with its reason, where the part plays nothing there, a loop's bass or riff, a letter past its scheme; the view's letters only for the parts playing), the taken letter's onsets or pitches changing in 59 of 64 songs; the page's take line for a selected bar's pattern (R, [ ], K, Delete on the bar, its bars marked, Changes' row with Hear it, removed with its message by a take covering it, in the undo, the ✎ entry and the link); Hear unedited (U), the song made with its settings alone, every change returning to the edited song first. Cut: the 760-1039 px sheet (the owner: the editor scrolls). Left: a melody letter borrowing another's rhythm not said on the page (the view does not carry `Borrowed`) | 2b | 3-5 |
| 2e | Every take. Built: a section's take of one concern (`TakeConcern`: Chords, its harmony streams and the chord draws inside its state and bar states; Plays, who rests and its textures), after a part's take and before the section's, drawn apart (`ConcernDomain`), on the wire as `concern`; a Chords take 0 under the section's take keeps the chords too, every chord name kept in 49 to 56 of 64 songs, the rest a part resting or reharmonising over the melody drawn again; a Chords take redraws the progression, rhythm or chord scales in 61 to 64 of 64, a Plays take the rests in 49 to 55. A part's take across the song (the row head's, `Take.Section` none): after every section's and appearance's take, drawn apart from a section's part take of its number, reaching what a part take reaches in every section and in a section a form edit adds, not applied where nothing of the part plays (the soloist where it solos nowhere); a drums take across the song draws 232 of 232 other sections' drums otherwise, a section's drums take 0 keeping its bar patterns in 54 of 64 (the song's drum coverage reaching it); a soloist's take reaches its answers and expression alone, its line the section's, 8 of 17 songs with a soloist playing otherwise. A fill's take (`Take.Fill`): the drums' fill into a section's every appearance or one drawn again, nested on the line's seed, every other line as it was, drawn otherwise in 60 of 64 songs; not applied where the song has no drums, its drums mark the form, or no line can carry a fill into it (a cold start, a count-in, the drums resting or late); the view giving each appearance its fill. What the song chose where a value is given (`SongDraws.Chose`, the report's `chose`): the base, every facet, the parts, darkness, intensity, the mode, meter, tempo, key and swing, each drawn again from its own stream with the other values as the song has them; on the page, Chord changes and Who plays in the block's ⋯ menu (a part's take of a section engine-only until asked for back) with their rows, head badges (C⚄n, W⚄n) and Changes rows, and Keep the chords too (Shift+K), the chords' take 0 beside a part kept or alone at a part's own take or a head, its root progression kept in full and only the chords' names from the realized notes (a power chord, no chord where nothing pitched plays) changing in some songs; a part's take across the song at its row head, its cells' badges unfilled, a section's own take, its part's or its part's 0 keeping theirs and their bar patterns' takes, and the drums' fill take on a Drums cell's fill bars, at every appearance of the section it leads into or one, nested under the drums' takes (F⚄n); this song's own values at the map's corner (genre, key, mode, tempo, meter, mood, experimental, length, the facets folded), each row saying what the song chose, the chips as buttons with ● where a value is the song's, in Changes, the link, undo and D5, a panel change taking out the song's own value of the same thing in one change, a link's value this version cannot play set aside as not used; Use for new songs too on a value's row, one change giving it in the panel in place of the song's own, and Changes' folded Your settings for every song with Let the song choose; below 760 px the parts list in place of the lanes and grid (the selected section's chords, a row a part with its state, ‹ ⚄ ›, mute and solo, the header's Changes (n) sheet of ✕ and Hear it, its switch Every or This chorus governing the rows), Map & edit offered on phones, and Hear it on every take row in Changes from where its take is first heard; the edited songs drawing a take of one of these kinds beside an appearance's (`FormEdits.DrawOtherTake`). Left: a take being remade not shown on a phone, the phone's header three lines at 360 px; what the song chose of its drum pieces and length, which only making the song again would give; other parts' fills (a line's own place); a section's concern takes left kept when its take is removed from Changes or stepped back to Original, as its parts' 0s are; the page's chords lane naming chords from the realized notes, not the view's harmony | 2d | 9-11 |
| 3a | Section values. Built: the entries a section may be set by (`SongSets.Settable`: the genre choices RF set and `sectionLength`, `texture`, and by hand `section.energy`, `section.timeFeel`, `section.plays`, `section.key`, `section.tempo`, each a kind, a domain and where it lands, served by `/api/songs/options`), one resolver recording what was drawn and used (`SongSets.Decide`, `TracePoints.SectionValue`, the view's `Values` per appearance), and the section's energy set for every appearance or one, everything but its harmony following it (the harmony keeps the drawn energy), busier in 56 of 64 songs and fuller in 49, a lift into it moved in 45, another section's kit in 17; a section's bars (`sectionLength`, in `DrawPlays`, the length target planned at every section's drawn bars, so that a set plays only in its section and the song is longer or shorter by it) and its drums' time feel (half, written or double, beating a calm form's half time and its course's turns, a breakdown's half time beating it), reported where a pattern of three phrases rounds it, no drums keep its time, the drums mark the form, a drum solo or a breakdown plays, and noted where a deceptive cadence plays it once more, a time feel set moving the section's drums in 59 of 61 songs; who plays (a part's plays or rests per appearance) and how the parts come in (`texture`), each appearance arranged as the song would with none set and again with the sets it plays otherwise, the first recorded as drawn and what plays as used, each rule that plays a set otherwise (a breakdown, a calm form, the harmony held, never silent, a solo, a texture of one part alone, a pre-chorus, too few phrases or parts) told as its reason, a rests set beating the song's entry, the parts' joining into the section's next appearance and the hook intro quoting it noted, 176 of 188 plays sets and 79 of 128 texture sets played as set; an appearance's key (−5..+6 from the song's, in `KeyChange.Generate`, prepared as a drawn change is, 143 of 270 changes into and out of it led into) and tempo (one of the nine ratios, in `SectionTempo.Play` after its draws), recorded drawn and used per appearance, the tempo's drawn a ratio with no option, the song's first appearance keeping the song's key and tempo and a loop its source's key, as reasons recorded where they apply (an appearance taken out of its loop by a take judged as it plays), noted where the section's later appearances keep a tempo, a metric ratio carries it on, a neighbour folds an octave nearest the new key, the key lifts within it, or the hook intro comes or goes, 58 of 64 key sets and 58 of 64 tempo sets played as set; the edited songs drawing a set of one of these kinds on a section, for every appearance or one, after their takes (`FormEdits.DrawSet`), 52 of 64 played as set, the tests of what a song draws itself reading it without (`TestCorpus.Unset`). Built on the page: a folded Values group at a section's head, at Every or This (energy and key as steppers, bars, how the parts come in, the drums' time and tempo as selects, in bpm and its ratio), each row saying what the song chose, what is set and where an appearance plays it otherwise and why, the song's notes beneath, varies where the appearances' draws differ, the first appearance's key and tempo pointing to the song's row; ● on the head, boxed at This, Changes rows, Remove, undo, Use in every chorus, the link and the ✎ entry carrying them, a link's value outside its domain or one the server refuses set aside as not used; the page's domains tested against the server's. A cell's Values, Plays here, plays or rests in that appearance or every one, a resting cell's too, saying what the song chose, where an appearance plays it otherwise and why, the server's notes and where the song's own draws rest it some times, with its ●, Changes row, Remove, undo, Use in every chorus and the link; only for the parts the server offers who plays of (not the riff's twin or the soloist). Leave out of this song at a part's row head, this song's value `parts`, the Parts panel's plays given out for this song alone (`PartRequest.Plays`), its row kept with its cells empty, its Changes row, Remove bringing it back, Use for new songs too, undo, the link and the ✎ entry, what the song chose from `Chose.Parts`, a refusal shown as the server's reason. Left: a set key change led into only as often as a drawn one (half), and a section's swing the song's at a set tempo; a drums rests set not told where it leaves a drum the coverage joined there unheard (`DrumCoverage` reads the drawn rests); a last appearance's own bars not fading by them (`Fading` reads its section's), a variant's own time feel described as its section's; the Values not on the phone's parts list; an every-appearance set played otherwise in several appearances for different reasons told by its rules joined, at each of them (the server's `Overridden` names no appearance); a variant made by a set that changes nothing playing its rhythm part's pitches otherwise in the second half of a last chorus (seed 4, older than 3a) | RF, 2f | 6-8 |
| 3b | Chords and sound (the plan: chords as the genre's named progressions or numerals, the chords' pace, mode, meter and instrument per section, the Parts panel's instrument playing where a part plays its own and every switch still playing, the owner's answers of 17 December). Built: a section's mode (`section.mode`, the genre's scales, at the scale's pick in `DrawHarmony`, its chords drawn in it), the harmony's sets beside it (`HarmonySets`) recorded drawn, what the section plays with none set, and used, the song's first section keeping the song's scale and a loop the first's as reasons where they apply, the plays lean reading the harmony as unset; the override comparer a table (`SectionValueRules`), one entry a rule, `EveryAppearanceOnly` on an entry; a mode set moving the home in 22% of songs, the roots in 69%, the melody in 94%; a section's named progression and its chords' pace (`progression`, `harmonicRhythm`, the genre's, in `DrawHarmony`), a template the section cannot play refused, not bent, by a typed misfit (its count, a root its mode lacks above the section's home, a major fifth, a chord's quality, a phrase the pace does not divide) worded for a musician with its remedy and the other set causing it, a vamp or planing over it told, a pace over a vamp playing; of 2816 template sets over 256 songs a third played, 46% refused by the mode, 19% by the count; a section's own chords as numerals (`section.chords`, degrees 1-7 from its key, `SetKind.Degrees`), laid over its chords as a template is, centring them on the first where its triad is major or minor (the song's last section on its tonic, the song ending on its home chord), beating a template, refused by a count that does not divide with the counts that fit, compared as laid; the deceptive pass gained or lost by any harmony set told wherever it reaches, the first section's loops and the closing section's loop starting or stopping among them; other sections' notes moving in 57% of songs, voicings and lines carrying on; a part's instrument per appearance (`section.instrument.<role>`, any General MIDI program, the role's list served first, in `InstrumentsOverTime.Plan` by the part's source so the riff's twin follows the riff), a form holding the part told as the reason, its rests, its solo, the parts sharing its sound and those keeping apart from it noted, 99% of sets played as set; the Parts panel's instrument playing where a part plays its own and its own colours (its variants, dead notes, pinches) and every switch, drawn or set, as it is, on the page's player too (the file the server sends remapped by the part's own sounds it serves), the double-tracking following what is played: 139 of 256 songs sounding otherwise with an instrument given every pitched part, 20 gaining a second take where a switch drives it; the octave bass and the bass cycle in a switched instrument's range; a section's meter (`section.meter`, the genre's meters, for every appearance only, `EveryAppearanceOnly`, in `SectionMeter.Generate`, a set naming the song's meter its own, the first section's the song's), its phrases' bars kept, told where it moves a loop and the riff intro with it, a breakdown, the deceptive pass, its kit or another section's, the song's swing or waltz, the hook intro or a fill or kick-out into the next, each song-wide effect worked out against every meter set put back and told on each set taking part; a free section set another meter moving its drums in 91% of songs, the swing or waltz in 10%, the hook intro in 7%; the edited songs drawing a set of 3b's kinds too (`FormEdits.DrawSet`: mode, template, pace, own chords counted to fit, any instrument, meter for every appearance), 58 of 64 played as set, 3b's tests reading the sections a song plays first and last and each appearance's own record. Built on the page: Chords (the genre's templates named by their chords from the section's home, those it cannot play marked with their reason, or your own numerals, their counts that fit offered, one choice with the template for the row's layering), Chords' pace and Mode in a section's Values, the genre's options first, each appearance's offers, tonic, degrees and counts served by the view (`AppearanceOffers`), so the page names chords in the key it plays, a lift included, and copies no harmony rule; a cell's Instrument in its Values, at Every or This, the role's own instruments by name first (`roleOptions`) and every other General MIDI instrument after them, one outside the role's list "not in the list", a form holding it told, the row head keeping the part's own; Meter in a section's Values, set for every appearance at This too by the served `everyAppearanceOnly` ("Meter · every chorus only", "Meter set for every chorus (it cannot differ between choruses)"), the first section's pointing to the song's; a link's or a ✎ entry's instrument none of the 128, or meter of one appearance, set aside as not used, the domains tested against the server's; Keep the chords too left writing 2e's Chord changes take 0 alone, as the section's mode, chords' pace and chords set beside it as the unedited song played them keep nothing more: measured under a take of every draw of a section neither first nor looping (`KeepChordsReportTest`, 64 songs), the chords, by root and quality on every beat, the same as unedited on 16.9% of the beats under the take alone, 97.4% with the take 0 and 97.4% with the sets beside it, the same 156 beats in 7 songs, and alike with the sets or without under a second edit beside the take, the section's energy set otherwise 97.8%, its texture 96.8%, a section played again before it 90.8%, its meter 35.5% (its chords laid over other bars), as the take 0 keeps the streams those values are drawn from. Left: a part set to rest by who plays not playing again after its Delete (song AosujhD5x0g), and a rhythm part's row gone once it rests (song JcXhNusX5Rq), both at 3a's P2 too (`WhoPlaysTest.DeleteOnACellRestingByItsSet_TakesTheSetOut`, now and then by its random song); an instrument set leaving the strum figure unplayed not told (the trace still names strum); the plays lean not kept for a meter set without the lean given (API callers; the page gives it);  a closing section's breakdown flipping with its loop untested (no test song breaks down); the outline not showing every appearance while the meter's row at This is focused (interaction §4); an instrument's options not marked by the genre's pool; `WhoPlaysTest.APartRestedInASection_…` now and then finding a cell not playing again after the undo (1 run of 5, its random song unrecorded; its part now one playing in another section too, so that resting it keeps its row) | 3a | 6-9 |
| 3c | Every choice (the plan's 11 steps, the owner's answers of 18 December: a classification table and the readers allowed in place of `SetAt` and typed choices, doublings, a section's mutation, the cadence raise, the six-four, planing's modes, dominant chord scales and the surf drop left for later). Built, all the plan's 11 steps: the registry's audit (`RegistryTest`): every option of the genre's choices named by one entry (`Settable.Names`, 1267 of 2061), awaiting a step's entry, left for later with its reason (the section's structure, the owner's scope, seven found drawn below the song by the audit) or song-wide with its reason; the files allowed to name each choice, so often each, a second read failing; every entry recorded where drawn, a variant's too, over 128 songs; the line devices per section (`octaveBass`, `section.bassCycle`, `riff` power chords, chugs, drone and hook, `section.hook`, `sung` eighths, `section.twinLead`), each drawn value what plays unset after the section's rules (`Decide` with a typed rule: Loop, Breakdown, Twin, Excludes, Absent), a set turning another device off or reaching a loop told on it, a riff left out of the song told what its set still does (chugs mute the guitars' repeats; the riff's line heard only where a section is otherwise silent), the octave bass told why it plays none (no repeat, doubling, walking, leading), heard in 25 of 43 verses; the device report's shares now those played; the drums' and the band's devices (`ghosts`, `hatRolls` how often a bar rolls where no fill, build or stop takes it, in place of the per-bar chance, `push`, `polymeter`, `section.stops` per appearance, `ensembleHits`), decided where their stages draw them, a section's for its variant, each drawn value what plays unset after its rules (the push reading the polymeter unset, the polymeter stop time's and hits', stop time the texture drawn), stop time and hits opening a song that never stops (`OpensSongGate`, the song's stops traced as played), a loop's polymeter its source's, rules Marks and Requires added and Absent where the parts a device plays on rest throughout (song 115's first section, its bass resting, no longer holding a cycle no part plays, pushes now: 1 of 256 songs changed), a refusal of every appearance of a section recorded on it and one of some told (a solo's push, hits into no louder section), what a set reaches of another device told (a polymeter turning the push off, a stop or hits the polymeter, a stop taking the hits' bar, a source's cycle its loop), stop time and hits that nothing carries noted; played as set in 64-95% of sets but hits (33%, the rest recorded or told), stop time set in a chorus of a song that never stops heard in 64 of 64, hits into a chorus set louder in 37 of 64, 3.3 ghost notes a bar, hat rolls set every bar rolling every free bar whose hi-hat strikes every 8th and set at half 48% of them; a note's range as played one helper (`Realizer.RangeAsPlayed`), the tests bounding a switched instrument's notes by it; the page slice: each device's words served by the engine (`Settable.Group`, `Part`, `Words`: a label, a sentence of help, what may still vary, its ends, a share's whole; a setting's `Step`) through `/api/songs/options`, the page's rows built from them and naming none (`sets.js` `deviceOf`, `map.js` `deviceRow`, a setting's slider the rhythm's): Style at a part's cell in How it plays, Effects and tricks (n on, n set by you) folded at a section's head, ghost notes and a hat-roll share after the Drums cell's tabs, each with the song's drawn value, set by you and `●`, At This and Every, Changes, Remove, undo, the server's rules and reach notes, a row's control described by its state and help; each value a rule would play otherwise recorded before any is set (`SectionValueTrace.Refused`, the rule asked again of a switch's on and off, a pool's options and a setting's most, which draws nothing: 0 of 256 songs changed) and offered off with its reason in short and in full (`SetOffer.Value`), and an option the genre never draws marked "not one of Rock's" (`Settable.Chances`, the view's genre options); a link's device sets read by the served domains once served, a bad one set aside, and every set of a choice the page does not know by itself where the entries could not be served; the try-out a page test (`DeviceValuesTest`: a chorus's push turned off at Every in Latin, its notes changed and no other section's; a verse's bass given octaves at This in funk, the other verses unchanged); the harmony's devices (`turnaround`, `vamp`, `planing`, `deceptiveCadence`, Effects and tricks at a section's head), drawn with the harmony through `HarmonySets.Devices`, read as set where it is drawn so and as drawn in the pass with none set, decided under the pause and recorded where the section is made, the deceptive cadence once its passes are known (`DeceptivePlays`); their rules typed: a loop's its source's, a vamp holding a turnaround, a deceptive cadence and planing (nothing to slide), planing holding them, planing's mode left for later, a draw of its own no set reaches, and each device's condition (a last bar on the fifth already, the song's last section on two chords, a cadence home over two passes); a deceptive cadence set on in a song given a length a pass longer there, told, every other section's passes and the plays' lean as they were; set alone otherwise than drawn in a section of 64 songs, a turnaround played as set in 64%, a vamp in 100%, planing in 95%, a deceptive cadence in 17% (its chords mostly not cadencing home), the chords moving in 63%, 100%, 94% and 17% of their appearances (0 of 256 songs changed, 31 of 64 edited); the devices a stage decides (`section.pedal` none, home, dominant or drone, `harmonyDevices` inner line and suspension, `callAndResponse`, a section's for its variant; `soloAnswers` and `lineChords` riff and melody, each appearance's own), every draw made as before and the set's value read after it, the notes playing the set or the drawn, the record its rules: a pedal a loop's source's (Loop), none where the chords under its span never change (Vamp under a vamp, Requires otherwise) or no bass or pad holds it (Absent), a loop following its source's set; an inner line needing a chord held two bars that its line can fall through, a suspension one held a bar that its shape and its scale suspend by some way of suspending it (which chords it suspends and how left to the draws, its cadence's always, as its words say, so that the rule draws no sequence), and excluded where every such chord is lined or in stop time, each rule's cause recorded (`SongDraft.DeviceCauses`) and an inner line set keeping a drawn suspension out told, each traced as played (`TracePoints.InnerLines`, `Suspensions`); call and response set on in any section of even phrases (drawn a verse's still), none in odd ones (Requires), under a solo (Excludes) or with no answerer (Absent), told where its answers keep the solo part's out; the solo part's answers none with no solo part, under a solo or a counter-melody, or with no melody and accompaniment; the lines' stacks none on an instrument playing one note at a time, told by name, or where the line plays no note, written only where the record plays them; each refused value offered off before it is set; set alone otherwise than drawn in a section of 64 songs, a pedal played as set in 100%, an inner line in 11%, a suspension in 73% (heard in 44 of 87 appearances set on, the rest its chords drawn not to), call and response in 50%, the solo part's answers in 11% (81% in songs that answer half the time), the riff's chord in 23% (47% where riffs are common, a riff resting there Absent) and the melody's double stops in 22%, their parts' notes moving in 92%, 11%, 43%, 44%, 5%, 20% and 15% of their appearances (0 of 256 songs changed, 26 of 64 edited); a part's sound per appearance (`section.articulation.<part>` legato, roll, stabs, let ring, frames and dead notes, each part the options its role plays, `Articulations.Allows`; `section.tremolo.<part>` picked and built; `section.articulationMode.<part>` none, bars or accents; `levels` by the genre's parts, the drums as one; Style, served with their words, the levels' row the page's later), the part's song-wide draw its Drawn, every draw made as before and the set read after it, an intro's window and a hook intro playing as the section they quote, a doubled note as its source, the riff's twin as the riff; their rules typed: a calm or a plucked section's broken chords ringing and a calm one picking and building none (`StageRule.Calm`, added), a build only into a louder appearance, not into the ending, on an instrument struck again whose steps can climb (Requires, its cause recorded and worded), a variant none where the instrument has none the genre plays (Requires, its instrument named) or the form holds the part's program (Held); none of a part's sound where it rests throughout, its own stretch, an intro's window and the ending alike (Absent, `SongStages.PartRests`), a variant set there moving no other part; a variant set moving a part that keeps apart from it told on the set (`PartProgram.MovedBy` naming the entry), and a picking set turning a drawn build off or on told on it (its finer picking leaving the build no room to climb, or coarser room); a level from the quietest any genre plays the part, 0, to the loudest, 1, a velocity offset over the appearance's stretches in a stage before the notes (`SongStages.Levels`), the genre's level times the set's shift from the genre's own, the lone lift and a soloist's margin left at the genre's, as the help says; a set of a part the song leaves out not applied; set alone otherwise than drawn in an appearance of 64 songs, every articulation played as set (its part's notes moving in 8-95%), a tremolo set picking (55 of 64), a build set on refused by its condition in every free appearance of the corpus (no louder next, steps or instrument) but played as set wherever it may (48 of 48 in post-rock, its notes moving in 77%), a variant played in 8% (most instruments have none; a finger bass set on its accents heard on them in 5 of 31, the rest with no accent standing out of as many notes as loud), a level 23-34 MIDI steps between its ends, some 15 either way of the genre's own (0 of 256 songs changed, 26 of 64 edited); who solos and how per appearance (`section.solos` a switch over the parts that may solo, the solo part among them, `solos` trades, twins, hits, own, rolls and backgrounds, a group of its own and Effects and tricks, `section.instrument.solo` the solo part's instrument; their rows step 10's), the solo, its ways and the placed soloist drawn as before (`Solos.DrawWhole`, each way's draw apart from its use) and the set read after them; who solos every part playing the solo, a twin and the drums trading with it among them, the drawn soloists but those set off, a part set off never joining as a twin (the next free part twinning it) nor the drums set off trading, and those set on joining as soloists of their own where the solo does not take them already; its ways then each as drawn or as set, a solo under drums marking the form set not to trade keeping its own share; its backgrounds read as the appearance, arranged, backs it (`GeneratedSection.BackingOf`, one source for the parts a solo rests, `RestingWith`); their rules typed (`SoloDecision`): the first appearance none (`StageRule.First`, added), a breakdown, a calm section, a breakdown chorus, the head played out and a stripped ending none (Breakdown, Calm, Requires), the drums neither soloing nor trading where they mark the form (Marks), a part the song brings in later and a pitched solo where no melody plays (Absent), the drums soloing only alone or trading, trades needing the drums not set off and a pitched solo, hits a drum solo, rolls a solo on the tune, a twin one soloist and a part free to twin it not set off, backgrounds a riff or counter-melody resting free to back two passes or more (Requires), each cause recorded and offered off before it is set; a solo set moving the parts its section's later appearances rest told on the set, the solo part set off where the song placed its solo noted, the song placing it nowhere else; a part not the genre's soloist playing as set, marked not the genre's; a part's instrument set where it solos playing its solo too, unset songs as they were; set alone otherwise than drawn in the middle appearance of 64 songs, each part's solo played as set in 100% but the drums' (95%, 84% where songs solo half the time, the rest a pitched solo set not to trade), the parts resting moving in 46-100% of them and the texture in 6-82%, the drums' most; a way set alone played as set in 0-5% of the corpus's appearances, most playing no solo, and where songs solo half the time trades and a line of its own in 50%, rolls 28%, a twin 16%, backgrounds 11% (the riff playing on through most solos), hits 2%, needing a drum solo (0 of 256 songs changed, 25 of 64 edited); each drum's role per section (`section.drumRole.<drum>`, one pool entry per drum of `DrumGroups.AllDrums`, 3b's per-part pool shape, the four roles its options, set for every appearance only, a family of the drums' group whose rows are step 10's, served words only), its Drawn the role the song's kit plays it in unset, both of `DrumRoles.DrawSection`'s draws made as before, each drum set leading the role it is set before any the section draws into it, taking no other and playing in the kit in its role wherever it leads none (`SelectKit`'s `set`), the kit as unset where that plays every drum set so, recorded per section once every drum is heard and mapped to each appearance, none in a song that leaves its drums out (not applied); its rules typed: a kit drum in a section of percussion only (Requires), a breakdown's riff-locked kick leading the ground (Breakdown), each offered refused before a set; a drum the song lacks not applied; the coverage joining each drum where it joins it unset (`DrumCoverage.CoverAlike`), so that a set moves another section's kit only by a drum the section's kit takes in or leaves out, told on the set, of the section's sets together where more than one moves its kit; the lead a drum leaves taken by another or none and a lead another keeps told; ghost notes and hat rolls following the song's roles, as the words say; a chorus moving its hi-hat to colour and its ride to the time keeping its time on the ride, the hat in the kit, in 64 of 64 songs, another section's kit moved in 1-2 of them; each drum set alone to the next role in a free section of 64 songs played as set in 97-100%, the rest Requires, heard as set wherever the section's drums play but once (a colour ride striking nothing, as 1 of 96 colour drums unset do) (0 of 256 songs changed, 10 of 64 edited); the page's remaining rows: a part's level in its Style, the drums' in All drums, Solos here beside Plays here, each drum in the tab of the role it plays and of the one it is set, its role set for every appearance only, the meter's way, the entries whose options are parts or drum roles served so (`Settable.OptionsAre`), a pool's set in Changes named by its label; every entry's domain and words served (`Settable.Words` on every entry, `SongSets.SectionValues`, `PartEntries`, the General MIDI catalogue) and the page's hand lists gone, a link's sets kept until the entries are served; RF's unreported sets recorded where the set is dropped, through the record the other entries use, a rule typed and its cause in words (`PartValue`), only where it plays otherwise, drawing nothing: a pinned part's rhythm its genre's (Held, its feel as set), a loop's bass and riff its source's rhythm, feel and figure (Loop), a heavy appearance's arpeggio whole chords on its driven program (Held, the appearance's own), a drum role whose every drum doubles another's or plays on its feel (Excludes, the drums named) and a role no drum of which is in the section's groove (Absent, a fill playing by its drum's own rhythm), each drawn as it would play unset after its rule; each figure set laid otherwise recorded by its rule as the figures' stage lays it (`SongDraft.FigureValues`: a meter it does not fit, Fit; a calm section, Calm; a breakdown's kick with its riff, Breakdown; a figure it shares, a cycle across the bar lines, half or double time, the form or a stop, Excludes; a clave's side, Held; a loop, Loop; an instrument that strums none, no track to play it or its part resting, Requires and Absent; one no rule explains recorded excluded all the same, none of 748 over 256 songs set a figure of each player's, nor of the edited songs); a part's rhythm, feel, figure or arpeggio set of a part the song leaves out not applied, told the one way (`SongSets.PartOfEntry`); and the comparer wording every entry from its record (`SectionValueRules` covering every entry, `FiguresOverridden`'s reconstruction gone), each case forced and its record asserted (`PartValueTest`, failing without it) (0 of 256 songs changed, 0 of 64 edited). Left: who plays' Drawn reading the solo as set, not as it would play unset; a solo set's note on its later appearances told now and then where their own later rules keep their rests as they were; a set of one appearance rewrites the other appearances' Drawn after rules, as its variant's rules then read fewer stretches (a call's answered phrases, a chord lined), their notes as they were; the time feel's and the line devices' Drawn after rules, the harmony's, key's, tempo's, instrument's and meter's raw (the older `Decide`); refusals told only after the stages, as notes once a value is set, not offered off before (the band playing on under a stop or hits nothing carries, hits with no kick note to strike, a push kept out of a solo in some appearances, stop time's own bars taking the hits' or a fill's); a figure's arpeggio slots read from a section's first appearance playing as itself (`ArpeggioSlots`), so a section every appearance of which is a variant moves another's chords (a take and a set at its last, seed 6 of the edited songs), and a tempo set at one appearance moving another's chords, not traced; the edited songs at 19 December's offset failing 32 older tests at c07e709a too, the sets' and takes' tests meeting edits they were not written for; a pushed chord in a coursed section keeping the gate of the phrase it leads into, not the one it sits in (an edit's push, seed 1 of the edited songs); a turnaround set turning the deceptive cadence on in one appearance of its section alone, the section's trace not saying so (Chamber's seed 5 of the edited songs), whether told on the set unchecked; a set drum silent where its section's drums rest, the part resting, or where its drawn colour strikes nothing, no rule told; a drum role's rhythm, feel or figure set in a song that leaves its kit out but plays percussion reported not applied, the percussion perhaps playing it, as drum roles', ghost notes' and hat rolls' sets are; the clave's side's, the polymeter's and the bar rules' figure records drawing the raw figure, not what plays unset | 3a | 11 |
| 4 | Range export. Built: a part in one appearance as a MIDI file ("Bass in this chorus (.mid)" at a cell it plays in, `keepRange` in `midi-filter.js`): its notes as the cell counts them, moved to start at 0, cut at the end, the state in force at the start carried in, named by the block's label, `…-bass-chorus-2.mid`; one tempo map for it and the notes (`tempoMap` in `notes.js`). Left: the last chorus played again, which has no lane block, named by its column's label alone, so its file may share a name with another's | 1b | 1 |
| P | Public. Built: editor use counted as edited, not as the seed's (an edited song's events marked `edited` and kept without its seed, settings or genre, left out of the seeds, the versions, the funnel's listening past 30s and the ratings, which leave edited songs out on the page already; `map_opened`, `edit` by its kind alone, form, take, keep or set, any other detail refused by the server, every change counted once its song comes, one let go of for a later one's song too, `edited_saved`, and `page_open` of an edited link, counted under the dashboard's The editor; a listen told again where Hear unedited or a change makes it edited or not); a change in the map whose song the server refuses after the page's tries (429, 503) taken back, with any let go of for it, through a remake of the settings or Hear unedited too, the song, Changes, its undo and redo, the settings and Hear unedited as before them, said "Your change was not made:" and why, an undo or a redo "Not undone:" or "Not redone:"; the link's edits and version in its fragment (`#edits=…&v=…`, the editing view's `edit` beside them), which no server is sent, so that no length of link is refused for its request line nor sent on as a Referer, a link of the query opened as before and moved over, another edited link pasted into the tab opened; the link's length measured (`LinkLengthTest`, explicit, song 7Fq2, every kind mixed at every appearance and at one): 117 characters with no change, 1,317 with 10, 3,581 with 30 and 6,963 with 60; 2,000 is the warning, past which, from some 20 changes, a copied or shared link says it is long, with Save a copy (the smaller of the fallbacks), and 4,096 at 30 changes the calibration's bound against the encoding growing; a load test of rerolls (`RerollLoadTest`, explicit, the song route in-process with the server's queue, 32 made at once, 128 waiting, 4 a client, its cores as the process sees them, `DOTNET_PROCESSOR_COUNT` to size it as the VPS's), worst case, dev machine (32 cores, the users on the same machine, 20 s a phase, 20 December 2026): 4 users 33 songs/s, p50 0.12 s, p95 0.16 s; 16 users 64/s, 0.25 s, 0.29 s; 64 users 69/s, 0.95 s, 1.08 s; 192 users 73/s, 2.4 s, 2.6 s, 26% turned away with 503 and none with 429. The flag on in the public deploy too (`RMG_EDITOR`) | the owner, RF | 2-3 |
| DAW | The editor as a DAW (the owner's feedback of 21 December 2026; `plans/track-editor/daw.md`, every state kind classed in `daw-states.md`, the review in `daw-log.md`): a cursor and ruler, the scroll row with − Fit +, the inspector in one line a row with Override, value lanes, and playing lanes of the engine's timelines edited by points, effects started anywhere, the instrument at any beat. Built: the song panel's gap; every state kind classed (`LaneKinds`, `Aggregation` on a kind, `LaneKindsTest`, the explicit `LaneKindsReportTest`: of 64 songs, MixClosed and Pump never written, Tremolo, FilterDepth and AutoPan in 2 or 3). the ruler and the cursor (Position, Stop to the cursor then 0, a drag seeking once, the ruler's keys; the page scrolled short of the header and the ruler). A click on a block, a cell, a head, a bar or a bracket placing the cursor, every start from a place setting it, the cursor carried across a remake by its bar and its share of the bar, the song's end returning to it. The scroll row under the lanes with − Fit + in its head, the lanes' own bar hidden, zoom keeping the cursor's place. The inspector's order actions and the take line's ▾ menu gone (the concern takes in the block's ⋯ menu, opened by Enter and a context menu, Drop's reason reached by keys), "Override" for every set, messages and Changes target first. Every row one line with its Override box (ticked overrides with the value shown, the drawn one, unticked removes, a change ticks; at This and Every, varies, the nearest step said, the box off only with its reason; Delete unticks); amounts as sliders asking once on release, their true value beside them in short and in full in their title; a row's help, the song's choice and the page's own explanations in its (?) popover, a ! where a rule plays it otherwise, the server's notes of a set not heard kept on the second line; the corner's song values as rows, Composition's setting said; the chords' numerals said in the message line; the docked inspector resized by a handle on its edge, dragged or keyed, its width kept in this browser; the value lanes, under the grid at first and under their parts since 23 December 2026, one per value key with its segments, ● and !, a grid of their own for the keys, chosen by Lanes ▾ and kept in this browser, by default ten, one for each part and then the rarest changes, none repeating another, and every one overridden (`lanes.js`, a changing instrument shown in 29 of 32 songs); since 24 December 2026 a value picked from its row's list opened on the lane, a chord's too, and drawn over the sections beside it, an amount at the level each is passed at, and a curve drawn on a playing lane set as points; a segment selecting its cell or head at a This of its own and revealing its row, Enter to its values or its row and Escape back, Delete removing its override, Same as before by Shift+Delete or the row's button, offered only where it changes something; the playing lanes served in the song's view (`LaneEntries`, `LaneViews`: a lane where its kind plays, read-only kinds read-only, the notes' lanes per note or per bar as medians at their swung seconds, doubled notes left out of the line lanes; 17 to 88 KB a song, 4 to 22 gzipped) and their entries in the options; the playing lanes drawn read-only beside the value lanes (`playing.js`: their held scale, the adjustment axis, the velocity stems, the head's value at the cursor or the playhead, heights kept), under Playing in Lanes ▾, Tempo by default where it moves inside an appearance (9 of 64 songs). Points in the engine, the song's (E3a1): a lane's points in one appearance a set beside the others (`SetKind.Points`, `lane.<name>[.<part>]`, its option the points, "1:1:1.1 3:2.25:0.9g", bar and beat within the appearance, an adjustment added or multiplied, `g` a glide), kept apart from `SongSets.All` (`SongSets.Points`, `PointsAt`, an appearance's own list replacing its section's), checked (a lane not taking points, a part it is not for, a place below 1, a value out of range, two points at one place), landed as a layer "Points" by "Song points" after Key changes (Tempo, Fade) and "Mix points" after Mix filter, clamped to the lane's domain, each list's points past its appearance's end not applied with its count, a tempo point moving a hook intro's chorus reported, the unadjusted steps served beside the played; no stage after a landing writes its kinds. Points in the engine, the notes' (E3a2): every part's lane takes points (Velocity, Timing, Tone, Pump, Vibrato and Tremolo depth, Filter depth, Auto-pan, Reverb, Chorus), landed by "Points" after Expression on each note in a point's span where its kind plays, clamped to its domain (a note outside it never moved against the point), Timing's milliseconds turned into beats at the note's tempo and the band's hits kept on the beat, a doubled note taking its source's Velocity and Timing at its own place and its own part's sound, a vibrato started at its section's drawn rate and wait; a list no note of its part takes not applied with why (the part doubles another's there, plays no note, no filter plays, a driven guitar played twice sweeps no pan); a hook intro quoting its chorus's points; the span rule over every lane (nothing outside a point's appearance changes, 16 songs a lane); the edited songs drawn point lists, each lane's and part's from a stream of its own (`FormEdits.DrawPoints`, for the parts the song plays, 2.5 lists a song, 69% applied whole and 4% in part). Points on the page by mouse (E3b1): handles on the playing lanes' adjustment axis, filled for the list the cell plays as its own and hollow for every appearance's, a press selecting, a double click adding at the value in force (gliding after another point or under a ramp) or removing, a drag snapped to the beat, by 16ths with Shift, by steps with Ctrl, held between its neighbours, Delete and G, an appearance's own list edited at This and Every, every appearance's copied at This with the message saying so, the link's `points`, Changes' row per list, undo and redo; the faint line of a lane as it would play without the points served for the parts' lanes too (`UnadjustedNotes`); Velocity's per-note sums left out (30 to 168 KB a song; nothing reads them while a drag asks once on release). Points on the page by keyboard (E3b2): the inspector's Playing block for the lane and cell selected, under its own column head, Points, its row's box ("Own points: Bass velocity") ticked where the list it means is there, a tick copying the list in force there (every appearance's into the appearance's own at This, the appearance's own into every appearance's at Every) or adding a point at the start, an untick or Delete removing it, its second line counting the points, every appearance's under This and the appearances playing their own at Every, its slider while no list plays there adding a point at the start; a line per point with its bar in the appearance and the song's, a place stepper by the beat or the 16th held in its appearance and between its neighbours, a slider, Glide and Remove, Delete on it removing it, focus kept across a remake; Add a point at the cursor, off with its reason; the link to the value entry's row (the section's tempo, a part's level) revealing it; PageUp and PageDown selecting a cell's points, Enter to the selected point's line or the row, Escape back, Delete with none selected saying the row removes them all. Effects switched on (E3c): a Switch per part, `section.effect.<part>`, its options the effects that need a kind of their own (wobble, squelch, opening, echo, gate, detune; `PartEffect`), each landing in "Expression choices" per appearance and recorded there, drawn whether the part carries it there, played in the part's own drawn settings (`PartExpression` keeping the gate's pattern, the detune and a delay leaned to its gaps for every part, no draw moved; `SectionExpression.Effects`), overriding suitability (any instrument, any role, a gate holding the chords of a part it holds them for, at the song's start too, and chopping any other's notes as they are, a line's on a silent 16th falling silent, an echo every note of a part that plays no line), one filter at a time, a set one before a drawn one (the others kept out, told), an echo playing the part straight there, the twin as its riff, the snares echoing where the rhythm part does; their rows under Effects in a part's cell's Values (group `partEffects`), tremolo picking relabelled; Filter depth served and taking points where a filter is on; the edited songs switched one effect a part now and then, each part's from a stream of its own (`FormEdits.DrawEffects`, 14 of 64 drawn one, 7 changed). Points in the brackets (E3d): a list's place an appearance or a bracket, the count-in or the hook intro, or the ending's final chord (`Set.Bracket`, sent by `bracket` in place of a section, checked to name neither a section nor an appearance, one a lane in a bracket; `SongSets.PointsIn`), placed and landed by the same three landings as an appearance's, its bars counted from its start, a fade's and a strip's tail its appearances', an intro of entries the first section's, whose lists land over its window too; a bracket the song does not play a lane in not applied, one rule (`SongEnds.NotTaken`: "the song has no intro now", "the song has no final chord now", "the intro plays as the first section: its points are its", the hook intro's tempo and parts, which it plays as its chorus), served on each lane of the view for the page; the ending's own list added on what its notes carry, the line lanes taking points there, and the song's ritardando multiplied by a tempo point; the page's intro and ending cells taking points (a bracket's Playing block without This and Every, the ending's points on its final chord alone, a click on a bracket still selecting the nearest block); the song's ends traced (`TracePoints.SongEnds`) and the edited songs drawn lists only in a bracket that plays the lane, each lane's and part's from a stream of its own (`FormEdits.DrawBracketPoints`, 36 lists on 25 of 64 songs, 83% applied, 72% of all lists; 18 of 64 changed). Stepwiseness and note dynamics (E4): `stepwiseness.<part>` for the melody, the bass, the counter-melody and the riff, and `dynamics.<part>` for every pitched part's line but the pad's, the soloist's and the twin's, amounts in `PartEntries` (`SongSets.LineValues`) landed as a layer of the part's in the section, stepwiseness the given value less the layers above it (drawn the merged value), dynamics a factor ×0 to ×2 on `NoteDynamics` (drawn ×1); recorded where the part plays, a loop's bass and riff the section's they loop, an appearance's own a variant; their rows sliders at the part's cell, said "90%" and "×1.5"; a part doubling another's line throughout an appearance told so where a value set there is not heard (`SectionValueRules`); the edited songs drawn them on a stream of their own (`FormEdits.DrawLaneSet`, 31 on 64 songs, 28 played as set, 14 changed). Swing along the song (E5): the Swing lane takes points where the song swings pairs, in beats added to how late a pair's second note plays, held from 0 to a quarter of the pair (0.25 of an 8ths' pair, 0.125 of a 16ths'), landed by "Song points"; a point at the start of the pair it falls in and a glide a step a pair, so that each pair is swung as one, its ends on the beat, no place crossing another and every bar keeping its time; `Render.GetSwing` its spans from the timeline (start, where its groups are counted from, warps), so that an odd meter's groups stay where they were; a list in a song that swings no pairs, or a section whose meter holds none, not applied with why; a hook intro swinging as its chorus under the chorus's points and taking none of its own; the song's echo leaned by the song's own swing, so that a point leaves it; the page placing, dragging and stepping its points by pairs (the lane's `pairs`, served per bar, with its range scaled to the pair and why a section with none takes no points); the edited songs drawn swing lists where they swing pairs (7 lists on 64 songs, 6 applied; 3 of 64 changed). The instrument at any beat, its engine (E6a): a part's point list of choices, `lane.instrument.<part>`, each `bar:beat:option`, an instrument or `own`, the appearance's own (`LaneEntries.Choices`, `LaneClass.Choice`), laid over the instruments' plan as `SectionInstrument.Points`, drawing nothing and moving no other part's, nor the song's insertion effect; held to the next point, the ending on the last, an intro made of a section and the riff's twin with their sources; played over a form's hold and beside a part kept apart, both told, a solo on it too; the lines and chords placed in its register, a strummed figure and a line's stacks asked where they are played, the bass under a driven riff per phrase, and what a section or the song decides asked as planned, so that a raised return is raised around a point's notes and the broken chords' pulse stays; a point at 1:1 over the section's set; each point no note is struck on told; none in a bracket, told why; the edited songs drawn lists on a stream of their own (`FormEdits.DrawChoices`, 9 on 64 songs, 7 applied; 6 of 64 changed); 0.1% to 0.7% of the chords' notes outside the stretch placed otherwise (`ChoicePointsTest.RevoicingReport`). The instrument at any beat on the page (E6b): its value lane's points ticks along a segment, the instrument from there written after each, pressed, dragged, removed by Delete or a double click, a point at 1:1 the segment itself, on which its row's select, its box, Delete and Same as before act in place of the set it hides, said on the row; the points' block beside the Instrument row while its lane is selected, a line a point with a select, the appearance's own first ("The section's own (Piano)"), Add a point at the cursor, no glide; This and Every as any list's; what the server says of a list on its ticks, in its block and under Not applied, each appearance's and each point's own by the places the server gives them (`NotApplied.At`, `Overridden.At`, every lane's), a list counted left out only where it plays in no appearance; none in the intro and the ending, said there, and no such lane for the drums or the riff's twin; the options serving the lane (`join: "choice"`), the view what the appearance's own is where a point at its start hides it (`SectionValueView.Own`, 48 bytes an appearance, nothing for a song with none; 0 of 256 songs changed). Each part's lanes under its own row, the song's and the sections' under the column heads, folded by ▾ (V) and chosen by ☰ (Shift+V) or Lanes ▾, the grid and its lanes one tab stop; an energy, and any amount on its value lane, dragged up or down; a chord clicked to its section's chords; the highlighted row tinted with no line at its edge; "its own" said plainly over the page; the drawn notes at the song's tempo where the file sets a reverb room, an echo or an insertion effect before it (the tempo taken some 31 beats late before, `ATempoAfterASysEx_IsRead_ANoteAtItsTime`). Left: a pool's (feel, figure, arpeggio) drawn value served, which its box now takes from what plays, for its tick to pin what the song drew; a drawn value a rule plays otherwise served with its rule, for its ! to say which; the default lanes missing a changing instrument in 7 of 32 songs where ten or more keys change as rarely, often a section's feel in every part at once (a tie-break by lanes changing together measured and kept out); the inspector's slider sometimes not focused again after a remake under load (AmountSliderTest.AnArrowKey, 4 times in 30 suites, even at 30 s): to trace as a focus race; stepwiseness moves the lines little (`StepwisenessSetReportTest`): it sets how often a note means to leap, none at 1, but a strong beat takes its chord's next note, a third or a fourth away as often, so that the melody steps in 37.9% of its moves at 0 and 46.6% at 1, and the bass's bridge plays alike unset and at 1 in 53 of 59 songs; making it stronger would mean placing a strong beat's step by the scale, a musical change of its own, for the owner to decide; a part's lane's unadjusted steps served where points change it (E3b1, from the notes before "Points") (a lane segment's click placing the cursor with D1). The page suite's random songs fail one to three tests a run, a different few each time and each passing alone (a part's export in one appearance counting other notes, a bar's roll, a link's unused sets, octaves given to a verse's bass, failing alone too, one run in four, while it searches for a song that fits; a fill take; a hat roll's slider; a solo set's Changes line expecting "every" for a section played once; a part's plays set over the song's rest; `DeleteOnACellRestingByItsSet_TakesTheSetOut`, twice in 3 runs and 0 of 6 alone; `TheTryOut_AnEffectTurnedOffInTheChorus_IsAskedMarkedCountedListed_ItsNotesChanged_RemovedAndUndone`, once in 3 runs, 1 of 3 alone and 1 of 10 before E6b; `TheDiesWhoPlays_RollsWhichPartsPlayInTheSection_WithItsRowBadgeAndChangesRow`, once in 3 runs and 0 of 3 alone): to trace by their seeds. Failing on the day's songs of 22 December (offset 20809000000), the same before E3b1: 15 tests, from walk-up notes and deceptive cadences to set meters, chords and paces, to trace. Failing on the day's songs of 21 December (offset 20808000000), older than the plan: a doubled line's notes (seed 37), a role and a solo set at the drawn playing the song otherwise, an octave bass set with the articulations left out, who plays set | P | 23 |

About 92-122 steps; the smallest editor about 40-52. No new devices: the pocket is editable along the song by points (a
part's Timing lane, in milliseconds, the band's hits kept on the beat), never drawn per section; so is the
swing where the song swings pairs (its Swing lane, each pair swung as one), never drawn per section either, a straight
song staying straight; the lilt and the waltz stay the song's; single notes are not edited.

### Jazz metal (the owner's ask of 22 November 2026)

A preset after Tigran Hamasyan's trio, named for the style and no country (`jazzMetal`): a piano's left hand in octaves
and the bass in unison on a riff of odd groups over a plain 4/4 or 2/4 backbeat, until they meet again or the backbeat
cuts them short to keep its four or eight bars; static minor modes over a pedal or a drone, clusters and quartal
chords, almost no ii–V; ornamented folk-like melodies off the downbeat, doubled by a wordless voice; a quiet piano
alone, rubato, building to a crushing riff, through-composed, ending abruptly; fast 5/8 and 7/8 on a backbeat, 13/8, a
waltz now and then. Sources: Schumann, "Asymmetrical Meter, Ostinati, and Cycles in the Music of Tigran Hamasyan",
*Music Theory Online* 27.2 (2021), and the trio's own notes on *Mockroot* (Nonesuch); harmony, ornaments and drums
thinly sourced, their weights judgment to be asked. Already there: the cycle drifting and cut where its frame starts
afresh (`Polymeter.Frames`, a 6 played twice and a closing 7, "A Crane Came From Van"'s 19), the bass and the kick on
it, the piano on several parts (Cinematic piano), vamps, pedals and drones, clusters and quartal shapes, the dark
scales, 5/8 to 12/8, rubato openings, a part opening alone, the texture building, a form of its own. In order, each
leaving the corpus as it is with its effect off and measured on the same songs with it on and off. Built on 23 November
2026: a cycle closing on the bar (`polymeter.closes`, `Polymeter.CloseChance`, a genre's alone, drawn from a stream of
its own), its cell as often as the fewest bars dividing its pattern's hold it twice and a closing cell of a dotted 8th
or more the rest, 3+3+3+3+4, 6+6+4, 5+5+6 and 7+7+7+7+4 the commonest in 4/4, its snare on its own beats, a cell no
pattern holds twice drifting as drawn; to be asked against the drifting one once the preset plays it. And the melody
sung in unison by the counter-melody (`doubling.unison`, `LineDoubling.UnisonChance`, a genre's alone), in the melody's
register on its own instrument, a voice singing the line's note alone where the melody stacks a chord, 97% of its notes
in the melody's octave and the rest an octave off where its range places them; a part doubled by one pair a section, a
pair's every stretch of it alike, as a hook intro its source. And 13/8, two 8ths twice and three thrice in an order
drawn, a genre's alone as 9/8 is (`Meter.Options`). And a line scale of both sevenths (`LineScale.BothSevenths`, a
genre's alone as the pentatonic union is), the section's scale with the minor and the major seventh on the key's tonic,
a mode holding both as Hamasyan describes it: faint, as a line's scale reaches its passing notes alone, 0.6% of the
melody's notes on the seventh its scale lacks against 0.1% (`LineScaleTest`); to be heard in the preset, and taken to
the line's own notes should listening not find it. And the preset (`jazzMetal`), on 23 November 2026: the piano on
the melody, the chords, the riff and the solo, a finger or a synth bass, a voice on the counter-melody, a choir's pad,
a dulcimer or a koto now and then on the riff for a prepared piano's kanun and santur; 4/4 heavy, the odd meters beside
it; the guitars' choices off. Over 32 songs (`GenreIdiomsReportTest`): 51% of sections polymetric, 62% of their cycles
closing on the bar, 52% on one chord, 30% over a pedal, 15% sung in unison, the snare on 2 and 4 in 42% of bars as a
third of the sections play in half time, the tempo 135 on the average; the riff chugging in 12% of sections, though the
preset names none, as a fierce mood leans it. Asked as `jazzmetal-closing-cycle` (heard 0.59 apart in the songs it
would ask) and `jazzmetal-voice-unison` (0.19), each kept 6 to none (2 December 2026).

Later, should listening ask (P3): a cycle shrinking in a later appearance, 5 to 4 and 3 to 2, the climax's, as
`Polymeter.GrowChance` grows one; a section's last bar lengthened, seven bars of 5/8 and one of 7/8, as
`sectionChanges.shortBar` cuts one. Not built: modes of conjunct tetrachords not repeating at the octave, against the
scales' seven notes; quarter tones and a prepared piano, beyond General MIDI; konnakol, unsourced.

### Solo lines as patterns (the owner's ask of 5 November 2026)

Solos heard to play long straight runs up and back down, which players seldom do: a run's notes, its length times its
speed, outnumber the room it has, and the cells turn round at the range's end (`SoloLines.Cells`), half the arches at
the middle and wild ends (`SoloContourReportTest`, 0.20 arches a bar at the middle, 0.25 at the wild end, 13-17% of
run notes in straight walks of eight or more). Patterns of the scale are kept, a figure played again from an anchor
that moves on; slow solos with bends, held notes, releases, pauses, spacious soloists, quotes and riffs on the band's
rhythm are kept as they are. Done: the solo's range and its window, each phrase's as high as its peak, the climax's
phrase 4-5 semitones over the first, against 0.5-1.1 before; the run fitting its window, its anchor slowing or turning
the other way rather than the run turning round at the window's end, a walk of more than two cells anchored, arches in
one gesture 0.00-0.11 a bar against 0.02-0.21, cells spanning a minor seventh or more left turning; the soloist's own
figures (`SoloFigure`), the chord broken and a tapper's wide figure among its shapes, a turning one drawn, its anchor
moving every one to three cells and on the chord's notes or the scale's; a run's figure played two to four times by
its speed and the rest of its gesture a note of the chord held (`SoloLines.RepeatsAt`), 0.61 turns a beat at the
middle against 0.76 and 0.98 at the wild end against 1.33; a pause right after a run leaning away
(`SoloLines.PauseAfterRunOdds`), 4-12% of runs followed by one against 11-28%, the silent share 13-25% against 14-26%,
drum solos' pauses as they were; a note past the range's end folded back from it rather than its edge struck again,
and a run a motif's answer moves set out afresh where its cell would leave the range moved, run notes struck a third
time running 0.44-0.52% against 1.9-2.7%, the rest a run's last note held and the next run setting out on it. Postponed: one way a phrase, its
arches between gestures 0.01-0.03 a bar already, and a figure of the chord's notes re-anchored at a change, as the notes
past a change keep their step over the new chord's root and a run lands on its nearest note there. Left: a walk of cells of seven or nine, the
wild end's, still turning round at the window's end (0.11 arches a bar in one gesture at the wild end, 0.03 at the
middle), as its cells starting again a step on would leap back about an octave. In order, each measured by the report:

- **Listening:** slow solos with bends, heard by hand; the patterns kept on the fifteenth round's answers.

### Devices as heard (the audit of 11 November 2026)

After the broken chords' pulse, every device whose effect another decision may defeat, audited (a reviewer, read only)
and the riskiest measured in the notes. Guarded or measured already: ornaments, tremolo, let ring and held tones, the
walking bass, the melody's sequence, the riff's hook and repeats, the pedal, solo answers, fills, pushes, imitation,
bends and vibrato.

- **An inner line's steps** (built, `eb208249`): each quarter a change of chord, the chords cut there and struck again
  only where their next note came before the next step, so a fifth of the steps sounded nothing; struck now in the shape
  its bar plays the held chord in. Quarters the chords strike 77.6% to 87.5% (the rest where they rest a bar or more),
  sounding 73.1% of the lined time from 65.5%, 68.5% unlined (`InnerLineReportTest.Heard`); 7 of 256 songs changed.
- **The melody's hook over another chord** (built 11 November 2026, `3093edca`): the bar-level contour (57% kept over
  the same chord) failed a bar on one note; measured interval by interval (`RiffHookReportTest.MelodyIntervals`) a
  repeat moved as its first bar 80-83% over the same chord and 69-76% over another. Traced: nothing after the Notes stage
  moves a melody note; inside `LinePattern.Place` the hook leaves a chord's landing (13% of its notes) and the approach
  rewrites the note before a change after it, but the loss over another chord was `FitsHook`, a third of the hook's notes
  there clashing and placed anew. Built, as a pop hook comes back over its chords: a clashing note bent a semitone or a
  step to the nearest that fits, a common tone kept, every line's hook; and, a wild song's, the repeats moved along the
  scale with the root (`hook.moves`, 0-25-100, every preset naming the hook given the songs' own). Over another chord
  80-83% from 69-76%, 83-87% from 74-83% but its landings and approaches; 159 of 256 songs changed, the riffs' the most.
  Asked as `pop-hook-moves` (moves at 100 against 0) it measured 0.09, faint, a few notes a chorus apart; not asked.
  Left: the approaches and landings over a hooked repeat, which the hook leaves to the chords.
- **The counter-melody's register** (measured, the owner's "keep it under"; postponed, two attempts not paying): "under
  the melody" 77.5-84.4% of the time both sound, over it 11.6-17.3% (`CounterMelodyReportTest`), at velocity 0.32-0.34
  against the melody's 0.51-0.55. Its range moved down by octaves to an octave under the melody's middle
  (`Registers.Under`, tried) gave 86.7%: in 44 of 150 songs its instrument is at its lowest already, a flute (7), an
  oboe (6), a violin (4), strings (3), a piccolo or a clarinet over a jazz guitar's, a horn's or an alto sax's melody;
  the melody raised where the counter could not go down gave 88.9%, but moves the lead an octave for its accompaniment,
  undone. The cause is the instrument: the counter-melody's drawn apart from the melody's register. The fix, the
  owner's to choose: its instrument picked among those that sound under the melody's middle (`InstrumentRoles.Pick`
  given the melody's range, which the parts' octaves are drawn after now), every genre's pool kept but its high
  instruments under a low melody; or a descant over the tune allowed and left as it is.
- **Measured** (11 November, each a report, 128 or 256 songs at offsets 0 and a million):
  - *Line chords* heard as meant (`LineChordsReportTest`): on a melody whose instrument plays chords, 86% of the
    downbeats it strikes in a stacking section double stops, 12% not stacking; 10% of its bars strike nothing on the bar line.
  - *An alternating bass* (built 11 November): a section's bass alternating leans by `AlternatingOnHalvesOdds` (16) to
    a figure of strong beats (`Figure.Strong`, the boom on 1 and 3 or 6/8's 1 and 4) in a bar of two even groups where
    its genre's pool has one, the figure's notes on the meter's groups struck strong; and its cycle starts at the step
    its line landed the chord on, a fifth's landing going on to the root, a boogie from its root. Root and fifth on the
    meter's beats, one-bar chords Country 15% to 38%, Bluegrass 18% to 44%, Folk 16% to 53%, Celtic 21% to 50%, two-bar
    Country 55% to 87% (`AlternatingBassReportTest.Presets`); by turns on 97% of the strong notes after a chord's first,
    13-20% not alternating (`AlternatingBassTest`). Left: 3/4's one strong beat a bar, alternating across bars; Bossa
    nova's own bass figure, which the lean leaves. Asked against its own rhythm (`country-alternating-boom`, figure.bass halves
    at 0 against its own) it measured 0.15, faint, the bass's rhythm alone differing, a beat or two; not asked.
  - *The echo* (built 11 November, `cdcdd3c5`): its delay leaned by the share of its part's echoes falling in its own
    gaps (`Expression.InGaps`, `EchoGapOdds` 16), its notes swung as they sound, a twin as its riff, the cascade as it
    was: clear of the part's own notes Reggae 72.1% to 86.4%, Dub 69.5% to 81.8% (`EchoReportTest`), Dub's own lean to
    the quarter kept. Not askable: its with and without play the same notes, the delay the synthesizer's, which the
    questions' measure, comparing notes, does not hear (as it does not a pan); a measure of the delay's time and sends
    first.
  - *A soloist's landing* modest (`SoloLandingReportTest`): a chord tone struck on a change 36% with it, 29% without,
    landings drawn only for a run's note falling on the change.
  - *A call and response's answer* heard as meant (`CallAndResponseReportTest`): sounding 81% of its half, as rendered
    0.62 against the call's 0.65; 8% of the halves answered late, at 0.54 (their realized velocities, relative and
    below 0 where soft, had read as near silence).

### Rap as a beat (the owner's ask of 8 December 2026)

The owner heard Hip-hop's parts, all but the drums, "too musical", and IDM's too. Research (Hein's catalogue of
hip-hop's loops; Deruty on pitch in urban and electronic music, a track on one or two degrees, chords a minor part;
Adams on phrase in hip-hop without melody; Ohriner and Komaniecki on a rapper's narrow pitch) put a beat's pitched
parts as a loop of few chords, exactly repeated, under a voice. Measured over 64 songs a preset (`LoopnessReportTest`),
Hip-hop and Trap already loop so: their chords' bars played again exactly 93% and 94% (Pop's 74%), 1.4 and 1.3 chords in
8 bars (Pop's 3.3); so the cause is what the loop holds, not whether it loops: their chords' 3.1 and 3.3 notes at once
(Pop's 2.3), a tune in Hip-hop's verses (59% of them), horns with their vibrato and solos, and a band's parts each in a
rhythm and sound of its own where a sample is one. IDM, by contrast, plays a song: 3.2 chords in 8 bars, its melody's
bars repeated 45%, its range 13 semitones.

1. **Ask which** (the thirty-second round): every verse without a tune, bare chords, plain leads, each Hip-hop's,
   and Trap's bare chords; every one taken, its patch laid in the presets (12 December 2026).
2. **The presets retuned by the answers**, data only, each change asked against the preset as it was: Hip-hop's and
   Trap's by step 1's patches; IDM's on 12 December 2026, its sections on the first's chords (`loop` 60-60-40), now and
   then on one (`vamp` 10-20-30), a chord a bar the rarer (`harmonicRhythm.oneBar` 50 to 5-10-30), its melody on a hook
   (`hook` choruses 80-80-60, sections 60-60-50, moves 0-20-60): 3.2 chords in 8 bars to 2.7 (about 0.4 of them its
   broken chords' bars counting part of a chord), its melody's bars repeated 45% to 60%, short of the 2 and 70% aimed
   at; asked as `idm-loop` (0.74) and `idm-hook` (0.29), both kept on the owner's word (12 December 2026). Measured and let go of, moving nothing: AAAA leaned harder, the
   same root (`rootMotion.same`) and progressions drawn rather than named. Should the owner hear it still a song's: its
   broken chords fewer, and its melody resting at half a phrase (`sung.halves`) as Hip-hop's and Trap's do.
3. **A sample's texture**, should the bare chords be kept and the parts still be heard as a band: a section's chords
   struck on its hook's or its melody's onsets, one part in one rhythm, as a sample or a band's block chords play,
   state before the notes, its own stream, by the sound facet; Hip-hop's first, and the chopped loop (#352) laid on it.
4. **A recited line**, should the verses be kept with a tune and the tune still heard as sung: a `LineProfile` of a
   narrow range that mostly stays on its note, a section's by a genre's chance, its own stream, asked against verses
   without a tune; a chant's and a shouted punk line's too.

### A groove's mutation as a song's and a section's (the owner's ask of 13 November 2026)

The owner heard IDM's drums change between sections and not within them. They did mutate within them, a bar's edit
kept by the bars after, but thinly in every section: 2.2 edits an appearance, a bar's hits unlike its section's first
bar's 3 to 5 points above the same songs without (`MutationsTest.Report`). Research of real IDM (Attack Magazine's
breakdown of Aphex Twin's "Vordhosbn", Lyon on Aphex's loops, Sound On Sound on Autechre, 2004) found the beat's
evolving a track's choice, a static loop as idiomatic as a writhing beat; within a track, calm stretches thinned rather
than looped; the 8- or 16-bar grid kept in either; and two kinds of mutation, a pattern varied around its base and
restored, and a directed drift that accumulates. Built: the song's choice whether its groove mutates
(`mutation.songs`) and each section's (`mutation.sections`, by energy), a mutating section's bars editing far oftener
(`mutation.bars`), asked against the thin rate (`idm-mutation`, `techno-mutation-shape`). Left:

- **A pattern varied around its base** (a drawn option of the song, `drift` against `vary` by `ByConvention`): each bar
  a fresh variant of the section's own, its edits not kept, as a tracker's re-chopped break or a probability trigger
  over a base sequence plays; the accumulating drift built is Autechre's. To build after the listening question is
  answered, and measured against the drift by the same report.

### A broken chord's pulse (the owner's ask of 10 November 2026)

IDM's seed Aq3oqdqKlFi breaks Cm7 up and down in steady 16ths on a piano, "beautiful", and "should be more common" in
the genres with a piano, and a guitar's too (Lyrical, Ballad). The chords broke often, but in the part's own rhythm,
drawn for struck chords: a chord played its pattern whole 39% of a piano chords part's time and 36% of a guitar's, two
notes or fewer 44% and 46%.

- **Built on 10 November 2026** (`BrokenPulse`, a stage after the figures): a part breaking its chords where its own
  rhythm shows too little of the pattern a chord plays it in a steady pulse, quarters, 8ths or 16ths, the section's
  drawn among those its chords hold the pattern whole in, no faster than 8 a second nor its shortest note (a calm
  guitar's 8ths), a pulse each of the meter's groups holds whole, leaned by energy; its shorter chords on the same
  pulse, no speed of a chord's own. Whole from 39% to 68% (piano) and 36% to 72% (guitar), two notes or fewer to 13%
  and 15% (`BrokenPulseTest.Report`, 32 songs a preset); Pop's piano 42% to 89%, Ballad's guitar 37% to 87%,
  Lyrical's 23% to 80%; 910 sections of 1568 songs, 305 in 16ths, 443 in 8ths, 162 in quarters.
- **Listening:** Ballad's and Pop's piano, Lyrical's and Ballad's guitar, the song with the pulse and without: the
  Ballad's kept (`ballad-broken-pulse`), Pop's piano and Lyrical's guitar kept in the twenty-second round.
- **Left:** a part off the 16ths (Jazz's swung and triplet comping) keeps its own
  rhythm, Jazz's 1% to 2% whole unmoved; the pulse's chord size the most notes of its section's broken chords, a
  colour counted as one.

### Arpeggios as a song's vocabulary (the owner's ask of 11 November 2026)

Arpeggios differ in their order (up, down, both, a pedal, an order of no pattern), their rhythm (a steady pulse, notes
and rests of mixed lengths, a run up or down that ends past the chord's middle and is let ring, some notes at the
chord's start and some at its end), and in how they meet a change, a long pattern begun by one chord and ended by the
next. Today each pattern is a case of `Arpeggios.Pick`, reading its place since the chord came in (`Realizer`'s
counter, begun again at each change), the beat, the pulse and the bar for the three that need them (montuno, the
alternating thumb, the roll, this one also in `Articulations`); `BrokenPulse.Cycle` repeats each pattern's length; the
whole chord is one weight among thirteen patterns, so that a pattern added breaks the chords more often, and at the
wild end a section keeps them whole 1 time in 14; and every section draws its pattern and its colour anew, so that a
wild song plays a pedal in its verse, a montuno in its chorus and an order of no pattern in its bridge. The owner's
ask: one general mechanism, and the song deciding the few arpeggios it plays.

The plan, reviewed on 11 November 2026 for musicality, overengineering and generality:

- **The ladder:** the voiced chord's notes low to high, rung `k` its note `k mod n` raised `k div n` octaves, so that a
  pattern of four notes plays a triad's root an octave up and two octaves up is a span, not a pattern; `Realizer`
  turns rungs into pitches, its register and voice leading its own.
- **A figure:** a contour, a list of steps each a set of rungs (two struck together, as an oom-pah's dyad or a
  pinch, is a step), each rung by its place from the bottom or the top or by its function, the root or the fifth,
  which an inversion keeps, or drawn from a seed; and a rhythm kind, a steady pulse, a run then let ring, or notes at
  the chord's start and its end, sized to the section's usual chord length (`BrokenPulse.ChordLength`) and its pulse,
  never to a length of its own, so that a run keeps its subdivision and plays fewer or more notes rather than speeding
  up; and its colour. Each step on a slot of its cell, so that a note a loose figure leaves out shifts none after it.
- **The phase, built on 11 November 2026** (`Realizer`, `Arpeggios.Runs`): a run's place carried on into a chord too
  short to hold its pattern over the notes it breaks into, an arpeggiator's, and begun again where the chord holds
  it, the pattern changes or its section's pattern starts again; a pattern anchored on the bass (an Alberti, a pedal,
  pairs, root and fifth, a montuno, a thumb, a roll) and an order of no pattern begun again at every chord. A third
  of the chords broken upwards too short to hold their pattern (29-32%, Electronic's 10%), their first note the lowest
  of theirs and the next chord's 41-47% against 48-61%, whole ones' 57-66% (`ArpeggioPhaseTest.Report`); an anchored
  pattern's short chords their lowest first 89%. The measure reads the next chord's voicing too, which whole chords'
  65% shows; a measure by the pattern's own rung, once the steps are state (step 6), would read it exactly.
- **The rhythm kinds, built on 11 November 2026** (`ArpeggioRhythm`, `ArpeggioFigure`, `BrokenPulse`): a figure a
  pattern and a rhythm, steady (its own or a steady pulse), a run (its pattern once from each chord's start, its pulse
  one whose last note falls past the chord's middle, drawn by energy) or a split (its first half on the chord's first
  pulses, the rest on its last), the two let ring as each chord note sounds once; drawn by the song's chords facet,
  1-0.7-0.4, 0.25-0.2-0.3 and 0-0.1-0.3, from a stream of their own, where the pattern sweeps (up, down, two octaves)
  on an instrument that rings; a bar of a chord whose pass ended before it silent, ringing on; a note of a pass its
  voicing has no note left for left out after the notes (0.0% of 1795 in 64 ballads, `Arpeggios.NotesOf` counting
  the notes as the realizer voices them, an open chord's two, a held colour's tones the chord lacks). 521 chords run
  or split in 64 ballads; runs ending past their chord's middle 69%, a chord twice the section's usual length's run
  ending before it; their notes sounding to the change 100% (`ArpeggioRhythmTest`). Left: a run's ringing capped at
  a bar (`Articulations.LetRing`), so that a chord of two bars or more falls silent after its first; a genre's pool of
  the rhythms, none named yet, every genre the songs' weights.
- **Colours for the songs, built on 11 November 2026** (`ChordColour.AddedNinth`): the songs' own colour an added
  ninth, the chord scale's second where it is a whole tone over the root, so that it never leaves the chord's scale nor
  rubs against the root, by the chords facet 0-0.15-0.4; every figure's colour drawn with it into the vocabulary from a
  stream of its own, a part laying the same colour wherever it plays the figure, held tones dropped where a calm section
  turns it to an instrument that does not ring. A ninth on 4-15% of the figures, plain to wild (`ArpeggioVocabularyTest.Report`).
  The fixed ninth and major seventh kept the genres', as a major seventh over a dominant chord rubs its seventh and
  metal's dissonances are meant.
- **A figure's slots, built on 12 November 2026** (`ArpeggioSlots`, `Arpeggios.Ladder`; the owner's note, a pattern
  of 8 played 3+3+2 over a triad and 4+4 over a seventh chord, a picking hand's being the strings', not the chord's):
  each part's figure breaks every chord it plays through the song into as many slots, so that it sounds the same in
  its verse as in its chorus, the most notes its chords have but no more than one past the size most have; a chord of
  fewer on up the chord's next pitches above its top (a close triad's 1-3-5-8, its window slid down to 5-1-3-5 where
  the instrument has no room above), one of more its fifth left out and then its top; every pattern but those the
  same over every chord already (Alberti, the pairs, root and fifth, the roll) and those that keep to the beat (the
  montuno, the thumb, whose fingers the root's octave would take); up two octaves the ladder twice the slots; a stage
  before the broken pulse, which counts the slots, as the phase does. Sections whose broken chords break into
  different numbers of notes, by their first 8: Lyrical's 57% to 1%, Ballad's 44% to 0%, Pop's 44% to 6%,
  Synthwave's 51% to 10%, the rest a measure reaching a second bar (`ArpeggioSlotsTest.Report`, 64 songs each, the
  stage on and off); a figure's sections in different slots, when they were each a section's, 61% of the corpus's
  and 40% of Lyrical's, none since; every chord broken into its figure's slots (`EveryChordOfAFigure_BreaksIntoItsSlots`).
  A triad verse playing 1-3-5-8 throughout in a song of seventh chords heard better (`lyrical-slots`, `ballad-slots`,
  6 to none each, 17 November 2026). A spread voicing's top slot the chord's next pitch rather than its octave
  (1-5-3-5 over 48-55-64) measured too faint to ask (0.05 in Ballad, 0.13 in Lyrical, 18 November 2026), kept.
- **The vocabulary, built on 11 November 2026** (`Arpeggios.DrawVocabulary`): each chords part's, once a song, from
  a stream keyed by its track, one to four patterns by the song's chords facet (`Arpeggios.VocabularySizes`), drawn as
  a soloist's favourites are (`Generators.Favourites`); a section breaks its chords as often as the patterns that
  break them weigh against the whole chord at its facet, each genre's rate as it was, in a pattern of the vocabulary,
  as a calm section's guitar does. A part breaking two sections or more plays 1.29-1.50 patterns a song against
  2.00-2.79, three at most against seven; sections broken 21-42%, as they were (21-40%, the plainest quarter's 30%
  against 21% of 60 parts); two parts broken together 7.0% against 6.1% (`ArpeggioVocabularyTest.Report`, 256 songs).
  Left out of it as overengineering: a song's chance of its own to break its chords, the first favourite played the
  most and a lean of the figure to energy, the section's pulse leaning by energy already.
- **Kept out:** passing and neighbour tones, which, played again over every chord, rub against the melody; a colour
  is already a rung of the chord's own. Two frames, groups anchored to a chord's end and a reach for runs, which the
  cells and the phase rule cover.

Left:

- **Listening:** broken chords heard for their voicing, whether one voiced close sounds cramped where an open one
  (1-5-10) would not, before more patterns are added; a song's few figures against the sections' many before
  (a wild song's), a run up the chord let ring (Ballad's piano), a split leading into the next chord, a long run
  carried across short chords (Synthwave), the added ninth.
- **Postponed, 11 November 2026: the representation and a contour generator.** A generator of contours, six shapes
  over a span of one octave of the chord or two with a pedal below, above or none, was built and failed its review:
  one drawn contour in six replayed a named pattern, every contour of one octave played up or down on an open chord's
  two notes, a pedal over two octaves leapt up to 19 semitones every other note, and its index 0 stood for none. What
  it brought new, converging, diverging and a pedal above, was built as three patterns instead (`ArpeggioPattern.Converge`,
  `Diverge`, `PedalAbove`, the wildest songs', 0-0.005-1). The patterns as lists of rung sets wait for a need: they pay
  only where many patterns are lists, and the montuno, the thumb and the roll read the beat. A step of two notes struck
  together (an oom-pah's dyad, a pinch) waits for listening to the broken chords: the broken pulse, the ringing, a pass
  struck once and their tests take a broken note for one pitch, which it would change everywhere.

Later, should it settle: one ladder and step list with the soloist's shapes (`SoloFigure`) and the bass's arpeggios.

### From the review of 16 October 2026

The review's fixes are its plan (outside the repository, `rmg-reviews/2026-10-16/plan/plan.md`), done but its
listening queue (*Priorities*) and four findings partly fixed as designed (#54, #191, #369, #398); its three architecture
proposals are packages there, the holds written by their makers, the pulse on a place and one list of plays. What it
proposed beyond fixes, reviewed as plans, each one mechanism over a case each:

- **Figures as chances** (the foundations reviewer, #39), built: every figure across a half bar or a bar is played
  as a player varies it (`Figure.Loose`), its onsets and the player's own notes each by a chance, by how strictly the
  section plays it (`Figures.Strictness`, the feel facet's 1-0.9-0.6), exact at the plain end; a clave, the swing ride
  and the waltz kept exact as listening heard them, and a figure that follows a player or a pulse the same every beat (a
  double kick, a gallop, a skank) never loose. Heard better on Latin's tumbao (`latin-tumbao-varied`, 18 October 2026);
  the others (`FigureChancesReportTest`, notes on the figure at feel 0.5 and 1) the bossa nova's bass 93-84%, the
  tresillo 88-63%, the boom 91-46%, the chick 68-42%, the surdo 100-98%, the two-step 87-42% and the breakbeat's kick
  93-63%; the two-step's and the boom's measured too faint to ask in their genres (19 October 2026).
- **Waiting on figures as chances**, as each needs a player the figures do not reach: the conga's tumbao (#354, twelve
  presets name the conga), the reggae organ bubble on the pad (#355, Reggae, Dub, Ska), the boogie comp on the rhythm
  part (#340, Rock, Blues, Country, Punk, Funk rock; the bass's boogie steps shared).
- **Figures as they are:** the thrash or skank beat, the snare on every 8th's offbeat over the kick on the beats, a
  backbeat figure (#370, Thrash, Punk, Black metal, Ska, Metal); the arpeggiated bass, the bass breaking its own
  chord over `Realizer.GetChordNotes`, beside the octave bass (#402, Chiptune, the 16-bit game, Synthwave, Disco).
- **Form:** the turnaround intro, the first section's last phrase as an intro played as that section (`PlayAt`)
  (#363, Blues, Jazz, Soul, Country and five more); the AABB tune form, two forms of `SongForms.Forms` at weight 0 for
  a genre to take (#360, Celtic, Bluegrass, Medieval, Folk, Chamber); the last chorus up an octave, a chance of
  `lastRepeat` on the line raise the twin uses (#366); the tag ending, an `EndingKind` repeating the last bars with the
  cadence turned away by the turnaround's kinds (#342), after the others.
- **Lines and harmony:** the prepared suspension, an option of the appoggiatura holding the line's note over the change
  (#395, nine presets); the hemiola, a cadence's two bars in a meter of their own as the short bar is (#396), later.
- **Drums and sound:** the sub drop, the bass's root falling an octave on a drop's first beat by the riff's dive
  (#381, the ten presets with drops); a pocket ahead of the beat, the pocket's lean below zero (#387, Bluegrass, Punk,
  Thrash); the chopped loop, `Mutations`' swap and ratchet laid on a looping section's pitched parts (#352, Hip-hop,
  Trap, IDM, House, Techno, Drum and bass).
- **The swing's clamp at a section's own tempo** (#64): the pair's second note kept to 0.1 s at the song's tempo, so a
  section a fifth to a half faster (`SectionTempo`, 4% of sections at the middle) may play it near 0.07 s; the swing
  is song-wide state, and a clamp per section a swing of the section's own, put off until a fast swung section is
  heard rushed.

### Soul's reharmonisation (the owner's ask of 24 October 2026)

Built: the substitutes at a phrase's ends and a genre's kinds of them, Soul's secondary dominants and borrowed minors
beside its chords a third away (`reharmonisation`). A chord's 7th or 9th added where it is reharmonised was planned and
put off on 24 October 2026, measured first (`ReharmonisationTest.ShapesReport`, 64 Soul songs each reharmonising): a
substitute keeps the shape its chord drew from Soul's pool, and 64% of them play a seventh, a ninth, a seven-sus4 or a
thirteenth, against 60% of the appearance's other chords, the secondary dominants 80% (a triad 5%, a six-nine 9%), so the
chorus is already as thick as an arranger makes it. A chord's shape set as state, a layer over the pool as the scale is,
was reviewed with it and put off: the shape is the bar's state already (the pool and its index, a role's chord), stamped
on each note, and the notes' copies carry timing of their own (a pickup's next chord, a held note's shape on the change,
a polymetric part's), so a common layer would move those into positions for no device that needs it; taken up when a
second edit after assembly must set a shape, as the ending's home chord does, or a dominant's six-nine is heard to lose
its pull.

### Guitars as players play them (the owner's notes of 24 October 2026)

Measured over 32 songs of each preset before planning: Funk's rhythm guitar plays 59% of its notes on General MIDI's
muted guitar, every one of them a chord of three notes or more, Disco's 76%, Funk rock's 49%, and Funk's guitar riff
100% of its notes muted; the metal family's rhythm guitar has its lowest note at a median of MIDI 71-73, over a riff's
47-49, its single notes high; the driven guitars' range starts at E2 (40), where a Djent band tunes to B1 or F#1.
Reviewed against how the idioms are played, in the order to build:

Built on 24 October 2026: Funk's mute (the rhythm part's muted guitar out of the funk family's pools, a clean guitar's
dead notes on the muted guitar, the bar-muting variants gone, a bass slapping its accents in Funk, Funk rock and Djent,
Disco's and Djent's dead notes), heard and kept (`funk-guitar` 6 to none, `funk-slap` 5 to none), and the tremolo-picked note (#352), heard and kept (`surf-tremolo`). Left, in the order to build:

Built on 26 October 2026: the rhythm part playing the riff in unison now and then (`doubling.rhythm`, the metal
family's), a pair of the doubling's on the riff's onsets, its notes played as the riff's line in the riff's register on
its own instrument (`PartInstrument` at a note's depth), the riff's raise kept (Metal's 220 of 873 sections, 84% of their
notes in unison, `RhythmRiffReportTest`), asked as `metal-rhythm-unison`. Left:

Built on 27 October 2026: a power chord never inverted, its root at the bottom as on a guitar's low strings (a fourth 8-15%
of the metal family's rhythm notes to 2-3%, its distorted power chords 17-25%, `TuningReportTest`'s shapes), and the
rhythm part an octave down (`register.rhythm` 0 in Metal, Thrash, Doom, Nu metal and Djent, its median 63-70 to 52-56
over the riff's 47-50, Djent's 47 to 46, its notes within two of the guitar's low E 0-3% to 5-8%), asked as
`metal-rhythm-low` (5 to 1); on 28 October its chords open down there, root and fifth, no third nor colour (`OpenChords`, set
where a genre moves a chord part down), its full chords 10-25% of its notes to none, and a fixed shape a section starts
on moved whole rather than its fifth folded under into a fourth (`VoiceLeader`), the fourths 1-11% to none, heard 5 to
1 again; and a guitar tuned wherever the part plays one, a tuning its own's family's (`Registers.TuningOn`), a
register moving a part down only within its instrument as tuned, the tuning the one way below its low E, its floor a
chord's too, and moved once on an instrument a section switches to, not again: the metal family's notes below their
guitar's floor, up to 6176 a part over 64 songs (Thrash's riff, Metal's 2435, Djent's 2067, most on a guitar switched
to), to none, a rule of it, the songs' notes outside their instrument 403 to 254 and 42 to 20 on one switched to. Left:

1. **A rhythm guitar on the low string**, if listening asks for more than the doubling and the lower rhythm part: between, the second guitar chugs
   single palm-muted notes on the open low string under the first's power chords, or holds a low note ringing under a
   clean verse or a lead: a section's rhythm part on the low string, each chord its root in the riff's register, its own rhythm kept, the
   chugs' rule muting its weak repeats and an accent a power chord (Metal, Thrash, Djent, Nu metal, Doom). The register is
   the risk: two guitars and the bass in one octave.
2. **A genre's tuning**, built on 27 October 2026 for Djent alone and heard to work (`djent-tuning`, 6 to none twice),
   the other presets' next: `tuning` by role (riff, rhythm, bass), a semitone every 4 or so below 50, a part's range and its own
   instrument's moved by it as its frets' notes are (`Registers.Tuned`, `Realizer.RangeOf`), a chord's voicing kept in its
   octaves. Djent tuned by the song's sound from E at its plain end to E an octave down from the middle on ([50, 0, 0],
   28 October 2026; first B, a seven-string's, 29): its riff's floor E1 in 41 of 64 songs, F1 to C2 in the rest, its
   median 38, its bass with it but no lower than B0 (`Registers.LowestTuned`), its median 37 beside the riff's, a drone
   in C to D# back on the low string. General
   MIDI's guitars below E2 are their lowest sample transposed, which the owner's ear took. On 1 November 2026 the others by
   the measure (`TuningReportTest`, 64 songs each): Doom from D at its plain end through C to B♭ ([42, 33, 25]), its riff's
   floor C2 in 50 songs, B1 and C#2 in 7 each, its median 49 to 45, its bass's 39 to 35; Nu metal from D through C to B
   ([42, 33, 29]), C2 in 55, its riff's median 47 to 44, its bass's 40 to 35; Heavy metal as it is to the middle and D
   at its wild end ([50, 50, 42]), E in 59 and E♭ in 5, its median as it was; Thrash and Black metal as they are. Doom's
   tuned against E kept on listening, 6 to none (`doom-tuning`, 2 November 2026).
3. **No third low in any part**, should listening find a chord blurred outside the metal family: a chord part's notes
   below about E3 kept to its root, fifth and octave wherever it sits, the chords moved under the melody
   (`Registers.Apart`) and a low key's among them, rather than only a part its genre moves down (`OpenChords`); how often
   such a third sounds unmeasured.

### From the review of 22 October 2026

The review's fixes are its plan (`rmg-reviews/2026-10-22/plan/plan.md`). Its proposals, reviewed as plans:

- **A form as a cycle** (#122, the foundations reviewer), built as an experiment on 25 October 2026 and asked
  (`jazz-form`): a form that names its repeating part (`vvbv+`, `WrittenForm.Repeats`), played as many passes as the
  length comes nearest, each pass the same sections, at the songs' weight 0. Over 64 Jazz songs with it in place of AABA
  once and twice (`FormCycleTest.Report`): a bridge in 89% of the songs drawn, against 31%, a free form in 11%, against
  69%, and at the plain end 97% within Jazz's lengths, against 36%, two to nine passes. Heard 6-0 on 26 October 2026 and
  taken: Jazz's pool names it in place of AABA once and twice; its head played out since, a cycle of three passes or more
  leaving its last unsoloed (`SongForms.HeadOutChance`, 1-0.9-0.5, the last pass sung at the plain end 88% of the songs from
  3%); and the forms that are only longer copies folded into cycles (26 October): AABA twice into `vvbv+` (Bossa nova,
  Cinematic piano, Chamber), four and six verses into a strophic `v+` (Folk, Celtic, Blues, Bluegrass, Dungeon, Medieval,
  Soul, Country), Folk, Medieval and Country given lengths for them (a cycle played once where none is given, a rule of
  it), their free forms the fewer where a cycle fits the length (Blues' 23% from 30%, Dungeon's 44% from 59%,
  `FormFoldReportTest`); the length's chance of a free form the form facet's, leaned by how near the nearest form
  comes and exact at either end (`SongLength.FormChance`).
- **The cadenza** (#365), built on 1 November 2026 (`EndingKind.Cadenza`, `SongFormGenerator.CreateCadenza`): the band
  holding the last chord it played for a bar or two, struck once, the drums out, while the melody runs alone over it in
  8ths, a chord's note on the beat and its scale's between, sweeping on an arch of aims to the far edge of its range and
  back, slowing into the band's last chord together, held its bar by every part (2 November 2026, the eleventh round
  hearing its button's bass cut short under a pad ringing on), kept on listening so, 6 to none (`film-cadenza`, 5
  November 2026); its hold a solo (`Hold.Solo`), which the pushes keep out of.
  A genre's alone: Jazz's, Orchestral's and Chamber's 10-20-30, Film piano's 20-30-40. Over 64 songs that always end so
  (`CadenzaTest`): held 5.7 beats, the runs 11.3 notes, 66% on the chord, 32% of its scale, 66% by step. Left: the held
  chord is the cadence's dominant in 28% of them, the section closing on IV, ii or home in the rest, over which it runs as
  over a fermata; holding V7 itself would take a key change's dominant (`KeyChange.Prepare`), should listening find
  the others weak.
- **Put off:** the game loop (#369), the body replayed from its loop point into the fade as `PlayAt` plays a source:
  two presets, whose fade already replays their last section; taken up should listening ask for the loop.

### From the review of 3 November 2026

The review's report (`rmg-reviews/2026-11-03/report.md`); its first four fixes and its genres' frames built on
3 November 2026. Left:

- **A part kept apart from the melody's instrument outright** (#51, `InstrumentRoles.Pick`): where a role's pool weighs
  the melody's program first, the part takes the pool's next whatever its weight, Surf's chords the muted guitar in
  every song and Post-rock's the piano in 60%. Their pools given a second clean guitar (3 November 2026: Surf's chords
  on the jazz guitar in 31 of 64 songs, the organ 19, the muted guitar 14; Post-rock's piano 12 of 64 from 41); the
  mechanism, a lean down of the melody's program rather than its exclusion, redraws every genre's instruments and is
  put off until a listening question asks whether two parts on one guitar sound, as both styles play them.
- **The plays as the only walk** (#137): built on 4 November 2026 but its guard. A play knows its section's span and
  whether it is its own (`Play.Source`, `Play.IsOwn`), and the five stages that walked the sections where they edit notes
  walk the plays: the drum marks (an intro of entries' window marked, 16 of 32 against 6), the solos (a song ending on
  a solo ends on its soloist), the expression (a window gated and swelling as its section), the mutations and a long
  pattern's restatement. Put off: the guard, `SongMap.Sections` renamed so that a walk of the sections names itself (408
  uses, no behaviour), which only names the choice it would not stop; taken up should a review find the class a fourth
  time.
- **A read of state the song no longer keeps** (#130): its known reads fixed, a line's walk on 4 November 2026 and the
  drum solo's keepers and a figure's strike (#36) on 21 November with the accent carried on the note (#56 of 20
  November); left, the guard, a map filtered to the render scope failing a read of a composition kind, put off: a note's
  state is merged from its event's, its track's and the song's maps, the song's never filtered, so that a flag kept only
  where both merged maps carry it would miss the very reads it is for; scope would have to be tracked through every
  merge first.
- **Kinds that hold a choice declared additive** (#129, #13): `HeldDuration`, `ScaleStep`, `ArticulationIndex`,
  `ChordApproach`, `ChordArrival`, `ChordVoicingFixed`, `Program` and `SoundsAs` set a value outright but sum where two
  layers carry them, the class of `HeldDuration`'s fix of 2 November. To be lowest-layer-wins kinds (`LayerValue`), as
  `DrumStroke` and `ScaleAlterations` are, a deeper layer replacing and two of a depth failing; put off as a migration of
  its own, every read site of eight kinds and their layers' depths, each kind a commit, songs counted, rather than within
  a review's fixes.
- **The ending's final chord from a solo's notes** (#115): `CreateEnding` and `CreateCadenza` take the final chord from the
  last section as generated, whose melody notes a pitched solo then replaces within its span alone, so a song ending in a
  solo builds its last chord from the melody's state. The solo's own ending (1933dfef) takes its soloist's note; left: the
  other parts' shapes read where the melody stood, to read the solo's chord or the chords part's, should a song ending in
  a solo be heard to end off its chord.
- **A heavy section driving two parts onto one sound** (found fixing #158), settled on 18 November 2026 without
  asking: every driven chords, rhythm and riff part is double-tracked, its second take on the other driven guitar at
  the other side (`DoubleTracking.SecondTake`), so that each plays overdriven and distorted already; the two parts on
  the driven guitars in turn (`louderForms.apart`, built and reverted) would only swap the sounds' sides, which the
  questions' measure, deaf to a pan, put at 0.78 for Post-rock while hardly a difference is heard.
- **An imitation under call and response** (#10): a part doubling the melody rests with it, and holds its copy of the
  call's last note, by its copy's own position, which for an imitation, a bar after the melody, lands its rests and its
  held note a bar off. Medieval's, Orchestral's and Chamber's imitate and name no call and response, taking the songs'
  own 5% of verses. Put off: call and response would need each section's imitation and its delay, which the doubling
  decides in the draft and does not hand on; taken up with a doubling's plan the stages can read.
- **The final chord as a hold** (#123): built on 4 November 2026 where a stage edits notes, `Hold.Final`, which the
  pocket keeps together and the pushes keep out of, a cadenza's hold kept by the drum marks and the doubling. Left as
  walks: the 14 `!x.IsEnding` filters of stages walking the plays that are sections, which are a walk's choice rather
  than a stretch kept out of, and belong with the walk's guard above.

Its proposals, reviewed as plans on 5 November 2026, each against how the idiom is played and what it would cost:

- **A progression drawn from a template of places** (#80, the foundations reviewer): every progression, the songs'
  phrase, the blues' twelve bars and a genre's loop, one data form of places drawn by one loop, a named loop then leaned
  by the strictness, the motions and the mood as drawn chords are. Kept as an experiment, not built: every template so
  far was heard and kept as played exactly (`rock-loop`, `pop-axis`, `trance-minor-axis`, `surf-andalusian`, 6 to none
  each), so the case for a loop that drifts is untested, and the migration redraws every section's chords. Its first
  step, should a template need to vary or the templates pass about a dozen: Pop's axis as places beside the template,
  asked against it at a middling strictness; until then a loop is a template's data.
- **Three more templates, data only** (#302 the aeolian climb i–♭VI–♭VII–i, #314 the two-chord loops i–♭VI, i–♭II and
  I–IV / i–iv, #324 the circle I–vi–ii–V and the fifties I–vi–IV–V): built on 5 November 2026, each its genres' as the
  review names them, a major fifth now playing where the scale makes it major as well as where it is raised. Over 64
  songs each (`NamedProgressionTest`): Metal's climb in 7% of its sections, Symphonic's 5%; Trap's i–♭VI 22% and i–♭II
  4%; Jazz's circle 4%, Soul's 7% and its fifties 2%; Pop's, Punk's, Country's and Ska's fifties 1-3%. Left: each asked
  against the chords drawn, as the four before; `plagalTwo` named by no preset yet.
- **The verse palm-muted, the chorus open** (#276): accepted, an option of `louderForms` ("muted"), a quieter appearance's
  driven chords and rhythm part chugging muted 8ths, its louder ones open, by the heavy return's own Appear rule; the
  rock family's and Punk's, Power ballad's and Pop's. To build after the templates.
- **A beat's gap before the lift** (#284 and #298, one device): accepted, a third `dropKind`, the band resting the bar's
  last group into the lift, the melody's pickup and the drums' last hit kept, the silent bar's edit over a shorter span;
  Hip-hop's and Trap's first, Pop's, Rock's, Punk's, Soul's, Country's and Funk's beside the whole bar.
- **The vamp-out ad lib** (#311): accepted, a chance of the ending that the fade's replay is a solo on the melody's own
  tune (`IsOwn` false), Disco's, Soul's and Funk's about 60, no more apt wild than middling (CLAUDE.md), its own stream.
- **The Picardy third** (#333): accepted, a chance of the ending giving a minor song's final chord the parallel major's
  scale, as a borrowed chord's scale is set; Chamber, Medieval and Orchestral at their plain ends.
- **Open and closed endings** (#292): accepted, a phrase pair's first cadencing on the fifth and its second home, a chance
  of the cadence by the phrase's place in its pair, Celtic's, Bluegrass's, Folk's, Medieval's and Jazz's AABA.
- **The tresillo for the chords and the riff** (#281): accepted, two rows of `Figures.All` (3+3+2 a half bar, 3+3+3+3+4 a
  bar) for the chords and the riff, House's, Trance's, Synthwave's and Pop's to name.
- **Call and response beyond the verse** (#317): accepted as an extension of `CallAndResponse`, any section by a genre's
  lean and the riff calling where no melody plays, bar by bar at the wild end; Psytrance's description promises it.
- **The echo throw** (#286), **the solo break** (#279), **a calm intro** (#301), **a bowed double stop** (#328) and **the
  tune handed between instruments by phrase** (#330): accepted, each a genre's option of an existing choice (the echo's
  sends, `soloStyle`, an `IntroKind` played as its section's calm form, a `LineChords` way, `instrumentSwitches` by
  phrase), none a stage; taken up after the ones above, in this order, each asked against none once built.

### From the review of 20 November 2026

The review's report (`rmg-reviews/2026-11-20/report.md`), its packages in `plan/plan.md`. Its third architecture
proposal, a loop handed its source's frame (#74), built on 20 November 2026 (`SectionGenerator.LoopSource`, the loop's
feel and chords its source's); its first, the doubling planned at its stage and copied after the lines' last edit (#47),
built on 21 November (af058c9b to b3d3f30d), the bass's fill under a driven riff cut as dead with it; its second, the
beat accent added where the velocity is realized (#56), built the same day (89409df7, 3f181a81, 1f018b95), Pop's
four-on-the-floor kick now its own groove's accents (beat 1 0.37, 2 to 4 0.13-0.18).

Its two foundations proposals and fifteen idiom gaps, reviewed as plans, each folded into one mechanism where it
shares one, accepted, being built (21 November 2026, in this order); the first, a section's sound by its energy (#71
with #246, #272 and #289), built (6fc57224 to 42f204eb), the louder forms' lists kept (decided.md); the second, a
feel in groups of three (#33 with #259 and #387), built on 22 November (136c8c2f to 9d43f197): the swing and a jig's
lilt one decision, the waltz's early second beat one of its own beside it, so that a 3/4 song swings its 8ths without
it, and the pocket rushing below a quarter (Punk, Thrash, Bluegrass); the third, the inner line's suspension (#245),
built the same day (e36ca944), a stage of its own after the chords' figures, the seven genres naming it; the fourth,
the rootless voicing (#248), built the same day (6ffe7d40), the root left out where the bass's own line sounds, its
listening question jazz-rootless queued;
the fifth, a figure by the form's solos (#249), built the same day (2dc3315f), the bass walking under a solo by a lean
of its own, Country's and Bluegrass's pools naming the walk, its question country-solo-walk queued, at the
solos whose walk is drawn apart from their section's bass, its songs those naming the bass to listen to; the sixth, the band left to its riddim (#253),
built the same day (b34182d4), the drums and the bass one option of the parts alone, every stretch 4 bars, whether
Dub's want longer for listening to say, its question dub-riddim queued; the seventh, three figures more (#254,
#304), built the same day (2353d0ca), the cáscara laid on the drums it names and the d-beat beside the blast, its
question latin-cascara queued; the cáscara reaches a timbale in few Latin songs, since a percussion kit's ground
lead falls back to a drum whose main role is Ground, the timbale, and moving that is a change of its own; the eighth,
the modal shuttle (#275), built the same day (dc2c0b41), a named progression's roots kept from a borrowed mode with it,
its question celtic-modal-shuttle queued; the ninth, the build's stutter over the build (#287), built the same
day (b56dec3e), on the snare roll's grid as it is, 8ths to 32nds over its three bars, its question trance-build-stutter
queued; the tenth, the channel echo (#305), built the same day (067e3023), on the counter-melody's track and
so as rare as it, a copy sounding as another part placed as that part, its question fmgame-channel-echo queued;
the last, the deceptive cadence (#302), built the same day (f06da862), a section playing its pattern once more, the
song's length reckoning it, its question chamber-deceptive-cadence queued. Every one built; eight of their
listening questions queued:

- **Parked, the phase loop** (#265): a part looping its own phrase of a length that does not divide the section's
  pattern (Ambient, IDM) needs a line placed by its own loop rather than its section's patterns, which every line's
  placement, its leading and its fills assume; parked until a genre's listening asks for it.

### From the review of 27 November 2026

The review's report (`rmg-reviews/2026-11-27/report.md`), no high finding; its first four items of "fix first" being
worked (29 November 2026): the tests failing at its two offsets, the ensemble hits, the rootless chord over a pedal and
a solo's tune across a key change.

- **The cliché's chords as struck** (left by #66, built 30 November 2026 as `Realizer.Struck`, the notes a chords or bass
  track strikes, again at a change, from its state, which the realizer, the bass under a rootless chord, the band's
  chord a line keeps to, the solos' band and the suspension's steps read): `InnerLines.HeldChords.At` and `NotesIn`, the
  cliché's played chord and its shape's check, still read the chords' own events, not those struck again at a change.
- **Left by the section's course** (#288, with #75; built 30 November 2026 as `course`, `SectionCourses`, the loop's
  gate its first reader; the time feel its second, `SectionCourses.Turn`, its readers a genre's, `courseReaders`,
  7 December 2026, Techno's both and Post-rock's the feel alone): the feel turns only a section that departs from the
  song's time, a step at a phrase in its course's lowest or highest third, 3.3% of Post-rock's bars and 1.0% of
  Techno's, but a bar the form wrote into (a build's roll, a cut, a polymeter's cycle) and one whose halves fall off its
  beats; a section in the song's time stays in it. It turns the drums as generated, a bar's first half stretched
  over it or the bar pressed into each half, not a groove drawn afresh in the new time; and what reads a section's
  feel still reads its own, not the bar's: a drum figure kept out of half and double time, a backbeat added, the
  snare's drags, the fills and the ghosts (`Figures`, `DrumOrnaments`, `Fills`, `Ghosts`); and a bar turned quicker
  keeps its hats as they were while its kick and snare double, which listening may ask to press too. The gate as built is heard on the bass and a broken chord part, a riff of 16ths little, as no note is cut
  below a 32nd; the texture's build and thin are left as they are, a later reader.
- **Left by the drawn strum** (built 7 December 2026, `Figures.Strummed`, `Figure.Hand`): a section repeats its one
  bar exactly, as the strum is no longer loose, its variation the section's draw rather than the bar's; a part's
  instrument is read at its appearance's start, so that a section whose instrument changes within it strums or not
  whole; and Country's sections strum in 2.6% (5 of 64 songs), down from 7.7% once its pianos no longer play the
  pattern, which its weight could raise. The strum down on every beat counted from the beat (`Articulations`), a
  compound beat's three 8ths down-up-down, reaches every guitar's chords in 6/8, 9/8 and 12/8, not the strum's alone.
- **Left by the strum in more genres** (built 7 December 2026, the strum named by Celtic, Rock and Blues, the 16th
  `scratch` by Funk and Disco): Disco's sections scratch in 1.6% (4 of 64 songs), as its chords' clean guitar is one
  instrument of six, the electric piano's the most; the guitar its description names scratching would scratch more
  were its weight raised or the rhythm part to play figures. The scratch's dead strokes are palm-muted, short and
  soft, not switched to General MIDI's muted guitar as a part's dead notes are on a clean or a jazz guitar. Not Bluegrass (its boom-chick), Punk (every stroke down,
  another hand), Reggae and Ska (the skank) nor Surf rock.
- **Left by the figure's gate** (built 7 December 2026, `Figure.Gate`, four to the bar's chords let go of at 0.45 of
  the way to the next): a gated figure on a pad or strings chops it as on a guitar or a piano, which an instrument's
  gate would spare; the gate adds to a section's course's (`GateLength`), which no genre naming four to the bar plays.
  `sixEight` plays exactly in 32% of Folk's bars at the plain end, its notes on the figure 83%, the chords striking a
  change on 1, which the chick leaves out.
- **Four figures more, left** (built 30 November 2026, `fourToTheBar`, `doubleSkank`, `dembow`, `strum`; the strum drawn,
  the scratch and four to the bar's gate 7 December 2026): Ska's skank struck twice on every offbeat 8th dropped
  (7 December 2026), too quick at Ska's tempos and no idiom found for it.
- **Backgrounds behind a solo, left** (built 30 November 2026, `solos.backgrounds`): a counter-melody behind a solo
  sits over the soloist in some 10% of its backgrounds (5 of 51 over Jazz's, Soul's and Ska's 64 songs, all on the
  counter-melody, whose range leaves no octave below): kept under it by its register, or left out where it cannot be;
  and Jazz's later passes backed in 12%, under the 40% drawn, as only a song with a counter-melody or a resting riff has
  a part to bring in.
- **Left by the last chorus up the octave** (#284, built 30 November 2026 as `louderForms.melody`, `OctaveUp`): the
  song's last louder return raised whole only where its melody has room within a fifth over its part's range and its
  instrument's top, which the Power ballad's last choruses have in 16% of its songs but Pop's, Soul's and Rock's, whose
  melodies sit at their part's top or on a short-ranged sax, hardly ever (0-5%); a tune that went up would need its
  earlier choruses placed lower in the range, a melody placement of its own, not yet worth it.
- **A drone with neither bass nor pad** (#291, deferred): a song leaving out both, a quarter of Medieval's, holds no
  pedal (`SectionPedals.Holders`); the chords part, the one left, would drone only by losing its changes, so none is
  held until a part fit to drone, a counter-melody's held note or a drone of its own, is worth it.
- **Left by the triplet flow** (#299, built 30 November 2026 as `sung.triplets`, `MelodyLayers.Triplets`): a triplet
  bar is drawn afresh on its own rhythm, a cycle of a beat and a third down to its thirds, the line's pitches placed
  anew on it along the bar's contour rather than the straight bar's own pitches re-spaced; it plays only in bars as long
  as whole cycles of it (4/4), not 3/4, a compound or an odd bar; a walk into the next section (`LineFills`) still takes
  its bar's last beats in straight 8ths; and its flow is not pulled toward one repeated pitch, as a trap flow often is.
- **Left by the bass's walk-up** (#306, built 30 November 2026 as `ChordApproach.Walk` and `ChromaticWalk`, a
  `bassApproach` pool, `LineFills.WalkUps`; a chromatic walk over a whole step and the pool named by Folk, Blues, Soul,
  Ska and a little Rock on 7 December 2026): it walks only where the bass's notes as placed lie a third or a fourth
  apart, a chromatic walk a whole step too, so that a bass leaping a fifth the other way into the IV never walks; the
  walk choosing its landing's octave would raise it, but moves the landing note and so the line after it, a placement
  of its own, measured by the bass's leaps after a walk. A genre's pool replaces the songs' own approaches, whose wild
  end weighs every approach alike, so that the five presets' wildest basses take the scale step about twice as often
  as the songs' own, as Country's and Bluegrass's do. Reggae (the one drop walks no change), Pop, Power ballad and
  Surf rock name no walk.
  A walk into a section, the melody's lead-in and the riff's turnaround still read their scale at the note before
  rather than where they walk, and may hold a note where a sus chord's missing third is taken out of their way, both of
  which a walk-up does not (`LineFills.Way.Exact`, 30 of 256 songs were it every walk's).
- **Left by a quieter section plucked** (#309, built 30 November 2026 as `louderForms.pizzicato`,
  `SectionFormKind.Plucked`, 27% of Orchestral's quieter sections, Chamber's 30%, Cinematic piano's 14%): the pad's
  strings are left bowed, as a pad holds one chord a change with no figure to strike it again, so that Cinematic
  piano, whose only strings are its pad's, plucks its cello or contrabass bass alone; a plucked bass strikes its notes as
  the bass plays them, a held one once and left to die; and the other presets with strings (Symphonic metal, Power
  ballad, Post-rock, Ambient) name none yet.
- **Left by the cadential six-four** (#311, built 30 November 2026 as `Progressions.SixFour`, the bass holding the V's
  root as a pedal, `SectionPedals`): a bass figure's note struck from the bass's own note before it takes that note's
  landing, so that the bass's landings (`bassLanding`) are lost in a figure's bars, a chord's first note landing as the
  chord before's; a V half a bar long opens on no six-four, Chamber's sections changing two a bar 60 of 190, which an
  eighth-note split could reach; and a bass soloing over a six-four, as over a section's pedal, is held on the pedal's note.
### Genre conventions (the listening review of 19 October 2026)

The review of 16 October's unasked questions and every earlier verdict judged against the genres' conventions (19
October 2026), its seven steps built, each decided without asking where convention was clear (their commits say what
each moved). Put off, each its own plan:

- **A walking bass's line**, built on 1 November 2026: a bass figure that walks (`walk`, `Figure.Walks`), a quarter on
  every beat of any meter, each a note of its own the line moves on at, passing on the meter's backbeats between the
  chord's notes on the others (`Figures.Walked`); Jazz's (100 against its own rhythm's 10-25-40) and Ska's. Its bass had
  played its own rhythm, more notes between the beats than on 2 and 4, every note a strong beat's, so that it arpeggiated:
  in the sections that walk (`WalkingBassReportTest`, 64 songs), 2 and 4 off the chord 49% (11% chromatic), from 24%
  over Jazz's whole bass, by step 44% from 17%, the same note again 17% from 39%, 1 and 3 on the chord 97%; Ska's 58%,
  45% and 24%. Left: the repeats, the line's landings and restatements rather than the walk's; and the pickup an 8th
  before the bar line, which the walk, a pulse played exactly, leaves out, the bass's own (`LinePickup`) playing where it
  does not walk, should listening ask for a skip. Kept on listening, 6 to none (`jazz-walk`, 2 November 2026).
- **Rock's I–♭VII–IV loop,** built on 1 November 2026: a progression a genre names, played as named rather than drawn
  (`GenreChoices.Progression`, `Progressions.Templates`, a genre's alone), its roots in steps from home and the semitones
  each lies above it, which the section's scale must make, so that it plays over Mixolydian's I, Dorian's and Aeolian's
  i and never a major scale's vii°, a pattern of four chords or eight, from a stream of its own, the held home leaving
  it be. Rock's `rockLoop` (I–♭VII–IV–I) 40-35-25 against the drawn's 100: over 64 songs (`NamedProgressionTest`), named
  in 13% of its sections, 22% of the Mixolydian ones, ♭VII–IV–I heard in 15% from 4%, ♭VII–I in 37% from 43%; kept on
  listening, 6 to none (`rock-loop`, 2 November 2026). On 2
  November 2026 the others as data, every chord of a template major or minor where it plays, never diminished: the axis
  I–V–vi–IV (Pop's 70-50-30, Ballad's 30-25-20, Punk's 40-30-20), the axis in minor i–♭VI–♭III–♭VII (Pop's and
  Synthwave's 40-30-20, Ballad's 30-25-20, Trance's 50-40-30) and the Andalusian i–♭VII–♭VI–V, its V major wherever it
  plays, raised as a cadence raises it (`ProgressionTemplate.MajorFifth`), so over a natural minor alone (Surf's
  70-50-40, Latin's 30-25-20, Metal's 20-15-10, Dungeon's 20-20-15). Over 64 songs each, none of them heard before:
  the axis in 18% of Pop's major sections and 14-16% of Punk's, the axis in minor in 9-13% of Trance's and Synthwave's
  minor ones, the Andalusian in 20% of Surf's, 7% of Metal's and Latin's and 2% of Dungeon's, whose harmonic minor and
  Phrygian it never plays over. Pop's axis, Trance's axis in minor and Surf's Andalusian kept on listening, each 6 to
  none (5 November 2026). Left: Phrygian dominant's own iv–♭III–♭II–I, should Surf or Latin want it.
- **A key change's preparation as a genre's choice** (`KeyChange.PrepareChance`, 0.5 for every song): Black metal's
  jumps; put off until its key changes, named without a lift on 19 October, are heard.

### Bends and vibrato, and the backlog's conventions (19 October 2026)

The *Listening* backlog judged against the genres' conventions, and the bends and vibratos, which sounded out of place
or strange, timed in seconds and set by genre, its steps built (their commits say what each moved).

A bend's timing a genre's (built 21 October 2026, `bendTiming`): slow, in time, and late, a held note struck
and left a beat before it is pushed up slowly and kept bent, the Blues' 30-40-50, Country's and the Power ballad's
some, the songs' own 0-3-5; 24% of the Blues' bends on notes of two beats or more waiting. Put off: the blues curl, a quarter tone's bend on ♭3 or ♭7 over a major chord (a bend kind of its own, its depth in
cents, and the genres' data); the heavy genres' low tuning (*Put off*); a whammy bar's shimmer on a clean guitar's held chord, one bend over the
channel, a clean metal intro's, a new effect rather than a vibrato. Not built: a double stop's or a unison's bend, one
string bending under one held, which one channel's pitch bend cannot play; a guitar's narrow vibrato bending up
alone, inaudible beside its wide one, which does.

### Steadiness (the listening review of 21 October 2026)

A metal song heard changing its feel again and again and stopping in section after section (HsspOh5sKbj in Metal:
half time in every verse, double in every chorus, nine changes, its pre-chorus in stop time every time, the last one a
clean guitar alone for 25 seconds). Measured (`FeelChangesReportTest`, `StopsReportTest`, 64 songs each): a song holding
one feel throughout 52% of the songs' own, Rock's 27%, Metal's, Doom's, Nu metal's and Symphonic's 3%, Thrash's 5%;
feel changes a song 1.7, Metal's 8.2, Thrash's 12.5; stop time in 18% of the songs' own, Metal's 70%, Thrash's 84%;
silences of a beat or more a song 2.4, Doom's 5.2 and Black metal's 6.4 though they play little stop time. Every
section draws its feel and its stops on its own, so that a song of six sections nearly never keeps either. As real
songs have it: a song keeps its feel, a departure is an event, none or one in most genres (a half-time bridge or
breakdown, a gallop before the solo, a half-time chorus in Nu metal, Pop and Punk), two or three in Thrash's, Death
metal's and Black metal's riff sections, each keeping its feel as it comes back; a song stops in one place or two as
a feature, before a big section or at a phrase's end, stop time a section's in the blues, early rock and funk, Doom
and Black metal hardly ever; one part alone for a phrase or two, an intro or the break before the last chorus, never
a pre-chorus, which builds. One mechanism for each: the song draws whether it does the thing at all, by its facet and
the genre's chance, from a stream of its own, and only then do its sections draw it, leaning by their role as data,
the genre's per-section chances retuned for songs that do; how many departures a song plays the genre's data, not a
count of its own. In order:

- **The song's feel kept** (built 21 October 2026): a song leaving its time at all drawn first (`timeChanges`, the
  songs' own 0-40-40, Thrash's 80-90-90, Black metal's 70-80-80, Djent's 50-60-70), its sections' half and double
  time, its breakdown and a calm section's half time drawn only then, a bridge leaning to it and a verse and a
  pre-chorus from it; Metal's and Symphonic's per-section chances lowered. A song holding one feel: the songs' own 52%
  to 67%, Metal's 3% to 56%, Doom's 3% to 64%, Nu metal's 3% to 52%, Punk's 6% to 64%, Rock's 27% to 66%, Thrash's 5% to
  14% and Black metal's 3% to 19%, theirs changing as their riffs do; and a section's own tempo, meter and short bar in a song that leaves
  its time alone, the song's draw made before its meters, Orchestral's, Fusion's and IDM's raised: a song whose feel,
  tempo and meter never change, the songs' own 35% to 66%, Metal's 12% to 61%, Rock's 31% to 64%. Thrash's 12 feel
  changes a song and Metal's departures heard and kept (the tenth round, 6-0 and 5-1).
- **The song's stops** (built 21 October 2026): a song stopping at all drawn first (`stops`, the songs' own 0-50-50,
  Funk's 80-90-90, the Blues' and Latin's 70-80-80, Doom's 10-20-20), stop time and ensemble hits then drawn by its
  sections: a song in stop time, the songs' own 18% to 11%, Metal's 67% to 25%, Rock's 48% to 22%, Funk's 45% to 41%;
  silences of a beat or more Metal's 3.1 to 2.2 a song. Doom's 5.2 and Black metal's 6.3 not stops but a section's
  parts all resting at a phrase's end where one plays alone or the drums rest, the next step's. Metal's stops and
  Thrash's breakdowns, 2.7 a song, heard and kept (the tenth round, 6-0 and 5-1). A stop-time section's later
  appearances stopping again by a chance of their own (built 21 October 2026, `stopTime.returns`, the songs' own 30%,
  the Blues' 100%, Funk's 80%), its first always: stopped phrases a song, Metal's 0.8 to 0.4, Rock's 0.6 to 0.3,
  Thrash's 2.0 to 1.5, Funk's and the Blues' as they were.
- **One part alone, short** (built 21 October 2026): one part alone for an appearance's first phrase, the band coming
  in after it, the whole appearance only where it plays one phrase, and a pre-chorus never thinning nor playing one
  part alone: silences of a beat or more, Black metal's 6.3 to 2.0 a song, Doom's 5.2 to 3.0, the songs' own 2.3 to
  1.7, Metal's 2.2 to 1.7.
- **A song's own feel** (P3, deferred): a whole song in half time, Djent's and Trap's, or in double time, a skate punk
  song's, as the song's feel rather than its sections' departures.

### Solos, drum solos and Surf rock (the plan of 21 October 2026)

Drum solos heard as boring and underwhelming, a blues soloist heard to play too much, and Surf rock asked for as a new
genre; the sources on how solos and drum solos are built read, by genre. Measured first (158 drum solos of 128
songs): a third of the drum solos' segments a crash ringing with the kick, 17% the hands silent, their velocity 0.64
to 0.69 from the calmest third of intensity to the most intense, their intensity by place 0.52, 0.61 and 0.62, and 12
notes a beat their commonest speed. Each step one mechanism reused, a new decision from a stream of its own; the
soloists' genre options one choice, `soloStyle` (space, pickups, rhythm, chromatic). In order:

- **Drum solos** (built 21 October 2026): as rare as their genres' conventions, Jazz's in 25% of its songs and trading
  in 97%, Rock's in 5%, the others' 3% at most, so no data changed; dynamics as heard over the section's own (the hands
  by the solo's third 0.61-0.62-0.65 to 0.57-0.61-0.66, a run's accent over its middle 0.03 to 0.22), flams, held
  gestures rolled, crashes 5.7 a solo to 2.9; the groove its theme, opening every kit solo and coming back, varied
  round the kit; a build into the band's landing in 63% of solos; the fastest speeds a burst, every soloist's; cymbals
  of colour and the snare's rim; a solo over the band's hits (`solos.hits`). Left to listening by hand, a question of
  them finding too few songs among the corpus's first (a drum solo over hits in one Jazz song of 128 and three Rock):
  how the build, the rolls and the taps near a ghost's sound, the taps' floor among them.
- **Pitched solos** (built 21 and 22 October 2026): a folk genre's solo on its melody (`solos.own`, Bluegrass's 49%
  to 76%); pickups out of the rest or the release before (`soloStyle.pickups`, the Blues' phrases on one none to 21%);
  the spacious soloist (`soloStyle.space`, a spacious Blues solo silent 57% to 71% of its time, 4.1 notes a bar to 1.6);
  a restated motif displaced (113 of 369 in the wildest songs); a solo of two choruses building in each (Jazz's second
  starting at 0.56 to 0.32); a soloist riffing on the band's onsets (`soloStyle.rhythm`, Funk's notes on them 38% to
  45%); the climax's release on its highest chord note (the top note the release 2-8% to 17-23%); a run's chromatic
  approach into its note on the beat (`soloStyle.chromatic`, 2.9% of Jazz's solo notes). The eleventh round's second
  part asks `blues-space`, `blues-pickups`, `funk-rhythm` and `folk-melody`; Jazz's chromatic approach measured too
  faint to ask (0.03, twice), kept on the owner's word to be asked (23 October 2026). Retired on 22 October: `blues-space` (11-1), `blues-pickups` (6-0) and `surf-tremolo` (6-0)
  accepted and kept as built; `folk-melody` not told apart, the break on the melody a paraphrase (8-33% of its time
  quoting the tune, its notes sounding the tune's hardly oftener than a line of its own's, a third of them over a
  section never sung), rebuilt the same day: a break on the melody plays the tune whole, accented, moved by octaves into
  the part's range and its blue notes kept, and between its notes a steady fill on the 8ths, the chord's notes on the
  way to the next and a scale step beside it last, softer (the tune at 0.80 as heard, the fill at 0.69, half the notes
  the tune's), the solo's own gestures not played; only over a section an appearance before sang, and
  the tune as the first such appearance sang it, not as the solo's appearance would vary it (a section's repeats
  varying their tune, 20 of 49 alike), which left the listener nothing to match the break to; to be asked as
  `folk-tune` (0.71) against every break its own, then withdrawn the same day unanswered, the preset around it hiding
  any break: more than half its sections breaks, the tune on the breaks' own instruments, sparse. Bluegrass reworked
  the same day (measured over 64 songs; the song-shape rows now in `GenreDevicesReportTest` for every preset): breaks 52% of the sections after the first to 35%, songs with more breaks than
  sung sections 19 of 64 to 5; the tune on the fiddle alone, a singer's stand-in, and the breaks on the banjo, the
  rhythm part, and the guitar, the chords' and the solo part's, none on the tune's instrument (76 of 229 before); one
  banjo a song (57 of 64 with two before); the melody faster and fuller (4.2 notes a bar where it sings, from 3.1);
  verse and chorus three times first, a bridge in 3 songs of 64 (54 before); its description no longer promising a
  mandolin, which General MIDI lacks, nor playing ahead of the beat, which the pocket cannot. `funk-rhythm` still
  asked; `folk-tune` to be asked again on the reworked preset. Left: the breaks passed round the band, each
  break another soloist's, as a bluegrass band takes turns (seed 6's banjo took four of five); the kickoff, an intro
  played as a break on the tune before it is sung, which the rule of a tune sung before leaves out. Left: the climax's top note bent and shaken (8-15% bent), a climbing repeated lick, the
  enclosure.
- **Surf rock** (built 22 October 2026, a new preset as the owner asked): instrumental surf, clean bright guitars in
  a plate's heavy send (no spring among the synthesizer's rooms, so no drip), the double harmonic scale already one of
  the songs' (`doubleHarmonicMajor`), a whammy's dip a step down (`vibratoWidth.dip`), a tremolo-picked riff now and
  then, a surf drop into a louder section (`surfDrop.lifts`): 163 a minute on the average, sections tremolo-picked
  11%, 29 drops in 64 songs. The twelfth round asks `surf-tremolo`; the drop measured too faint to ask (0.05, a bar in
  a stretch, and 0.04 on 23 October 2026), kept on the owner's word to be asked at its bar, a device of few places
  that a measure over 16 s underrates. Put off: the tom among the timekeepers, a hi-hat's pattern on the floor tom: a
  genre's pool of the time role gives the tom the role, but the section's lead in it goes first to the drum whose own
  role it is, the hi-hat, so that the tom would need a genre's lean in the lead's choice (`DrumKitGenerator.SelectKit`),
  a mechanism of its own for one genre.

Put off: a drum solo's hand ostinato, a ride under the solo (Jazz's trades play over the band already); a separate
theme composed for a drum solo (the groove is its theme); vocal surf, General MIDI having no singer.

### Older rule failures

None at offsets 0, 1000000, 619000000, 716000000 and 942000000 (19 October 2026, every failure traced and fixed, the
review of 16 October's #296 and #302 among them), and at 1000000 and 619000000 after the expressive lines (20 October,
a climbing solo's ceiling over a narrow part's register fixed, Nu metal's dives counted over 128 songs), and at
1500000000 (21 October, five older than the steadiness plan: the band laid out in a drums' turn left to their fill, a
clap not taken for the kit in a section of percussion alone, a kick-out only where the groove plays on, Jazz's tempo
bands measured over 256 songs and Djent's gated pad over songs that gate); a new one checked against the committed
code before it is recorded here. Left:

Run again at 924000000 and 942000000 on 27 October 2026, after the review of 22 October's fixes (8 and 6 failing, every
one traced): a line's range widened past its instrument's top where the top cut its octave short, now down from the top
(an oboe's melody at 92 over its 91; notes outside their instrument 488 to 403 of 157959, 48 to 42 on a switched one); a
line on an instrument its section switches to placed in the part's range and moved by the octaves between them, a
counter-melody's run on a violin no longer folded at the range's edge (the run into a note above its range, seed 29 at
942000000, among them); four rules reading too much (a dominant in the section before a reharmonised one, a drum
solo's hits, the silent start's held opening, the mix's closing filter over a swell, a solo over no melody); and three
counts widened. The suite's memory there fixed by its fresh songs read a few at a time (`TestCorpus.Streamed`).

Run at 2300000000 on 28 October 2026, after the guitars' tunings (4 failing of 1828, each failing the same before the
tunings, at b66548de, every one traced): a section looping the first's riff and bass, a verse over the intro's riff,
playing them on the first section's instrument rather than its own form's, a heavy verse's clean riff left clean (the
line's program now its own section's, `SectionGenerator.PlayedOn`); a secondary dominant counted from the next chord's
step where that chord is a passing chord's or in a scale of its own, leading into a chord it is not the dominant of (no
dominant into such a chord now, as none across a key change); a solo's run crossing a change into a chord of raised or
lowered steps snapped to the nearest, a step skipped and its neighbour struck twice (the run's planned step taken up in
the new chord's scale, 40 of 256 songs); and a rule reading too much, a pushing section's crash struck an eighth early
in the bar where it sits out.

Run at 4200000000 on 2 November 2026 (2 failing of 1834, each failing the same at 56fcc7fa, both traced): a doubling
playing its source only up to its own last note's onset, the source playing on in the phrase that note is held over, so
that the bass under a Nu metal riff the verse's call and response answers with was left out of the answer's phrase
(seed 2, the phrase at 88), each doubling now to the end of its last note's phrase (104 of 256 corpus and 104 of 463
other songs changed); and a louder section's riff in power chords oftener measured over 256 songs, 64 there giving Nu
metal's 71% against 65%. Left:

Run at 5600000000 on 7 November 2026 (12 failing of 1875, each failing the same at e2e47e5b, every one traced), and
at 1000000 after the fixes (one more, a cadenza's): a section's instrument switch landing on the program of a part it
is kept apart from in the song, now one table for both (`InstrumentRoles.Apart`); a polymeter's part coming in in an
intro's last bar left out, every cell starting in bars it sits out; a cadenza's hold struck by no part where the band
rests the last section, under a drum solo or a bass's trade with the drums, every part now coming back for it as an
ending's do; a rolled chord rolled through stop time's rests; the closing soloist's own final chord under the
melody's final note it takes; and seven tests reading what their rule is not about or measuring too few songs (the
listening questions' seeds cut to an int past 2^31, a silent start's held opening twice, a figure of seven played
again leaping back as planned, a section's clavinet's dead notes, a build's note pushed an 8th early, a last
section's lift over 256 songs). Left:

- **One at 924000000, older than the review of 16 October** (the other, a percussion-only section struck by the intro's landing, fixed in 7c5ab3a6): a drum doubling a lead off the lead's beats (seed 26,
  section 9 at 672, a tambourine on the kick at 682 and 698, `DoublingTest`; traced on 23 October 2026 to `Polymeter`,
  which lays a drum bound to the kick from its own first cell apart from the kick's, so that the tambourine strikes a
  cell's start the kick no longer plays; to keep a doubling or accenting drum to its lead's notes as laid, the section's
  bindings would need their kind, a figure of its own on the lead's feel kept apart, a mechanism for one tambourine).
- **Three page tests seen failing once each,** their messages not kept: the seek readout's
  (`TheKeyChordTempoAndMeter_AreShown_AndFollowASeek`), the length's
  (`ALength_ShowsHowLongTheSongPlayed_AndGiven_IsAskedFor`) and the bar dragged by hand's
  (`TheKeyAndChord_FollowTheBar_AsAHandDragsIt(True)`, 19 and twice on 21 October 2026, only in the whole run, passing
  alone four times of four), to read when they fail
  again.

Run at 6700000000 on 17 November 2026 (11 failing, ten older than that day's commits, each traced): stop time's and a
drum solo's hits struck by every part sounding there (a polymeter's chords silent under a drum solo's hits); a broken
chord's slots within its part's range and up two octaves only where they fit (an electric piano's at 85 over its 71); no
verse over the intro's riff in a song without one; three tests reading what their rule is not about (ensemble hits under
a gate, a bass's own line fill under a doubling, a broken chord's colour over an inner line, a melody's solo over a
reharmonised appearance) and three calibrations given their range; and a test reading the chord a voicing strikes
rather than its scale (27 November, seed 42 at 308: a key change's V into its new key's tonic, a quartal shape of
Hungarian minor's i without its fifth, read as diminished).

Run at 7800000000 on 24 November 2026 (7 failing of 2028, six causes, every one newer than b46667f4, which passed them
all, each traced and fixed, no song of the corpus changed): the bass under a driven riff back as a stage of its own
after the instruments are planned, cut as dead in b3d3f30d though Nu metal's seed 118 rests its own line through a phrase
of the riff's (d359a5c5); a breakdown drawn before its section's kit, its ground led by the kick, a tom keeping the song's
ground having led it with the kick left out by the companion's chance of #71 (c7340489); a bass under a rootless chord
never struck again into its solo (bc08b74e); two tests reading what their rule is not about, a deceptive cadence's push
of the next chord and its inner line's chromatic step (a22536a8), and a calibration over 128 songs (d3aafcc3).

Run at 20789000000 on 2 December 2026 and at 20792000000 on 6 December (11 failing, each older than those days'
commits), traced on 7 December 2026: four calibrations given a wider sample (the restruck accents over 128 and 256
songs, the fill sounds and the changes' crashes over 256), two tests reading what their rule is not about (a note moved
before the song's start, which MIDI writes at 0; a fill's onsets compared finer than their rounding), a chord named
from a note held from an earlier change of the same mark, a run into a section where its range had no room to sweep,
a calm section left silent playing the riff it rests, a solo's held backgrounds on the shape of the chord before, and
the crash pushed without the drums bound to it (a triangle accenting it, seed 65).

Run at 20793000000 and 20794000000 on 7 December 2026 (14 failing at the second and 3 at the first, each failing the
same before that day's commits), traced the same day: three calibrations given 64 songs (the chords' figures' broken
chords elsewhere, the tunings, the half-diminished passing chords below); four tests reading what their rule is not
about (a solo's run going on from the cell the gesture before began, a fill a drum solo's build plays in place of, a
solo on the riff's part taken for the riff, a walk's start a short note just before it, not a leap an octave away);
and four rules broken, a stop-time hit striking a rootless chord where a fill's kick-out takes the bass out, a doubled
bass note held into a pedal not struck again on the pedal's note (the six-four's), a part's walk into an earlier
section it rested after taken for one into the next, and an inner line falling where a later shape of the chord snaps
its fallen note back onto the root.

Run at 20800000000 on 7 December 2026 (15 failing of 2115, each failing the same at 27384267, before that day's
commits, but one the questions' own, written under a build mid-edit), traced the same day: a calibration given 128
songs (a kick-out's bass solo sounding); two tests reading what their rule is not about (a silent start's note held
from the first beat, struck for a later chord, and pushes an eighth before a lift's window); and six rules broken,
Soul's reharmonisation trying its substitutes over a suspension's marks (a crash, six tests), a pushed kick taking a
fill's sound for the bar's, a silent start holding a gated piano's stroke across four bar lines, a hook intro's first
note waiting its vibrato for the slide it no longer has, a kick only in sections of percussion alone never landed, and
an early landing traced under the next section.

Run at 20795000000 on 9 December 2026 (3 failing, each older than that day's commits), traced on 12 December: a test
reading what its rule is not about (a rhythm part whose patterns came out empty in the one section that lets it play,
seed 26), a rule's sample of one song (the backbeat's +1 from the snare's role looked for in the first song alone, which
a section moving its phase back leaves without it), and a rule broken, a polymeter's snare cells taking a clap of the
snare's group bound to the kick off the kick's cycle (seed 105).

Run at 20799000000 on 12 December 2026 (7 failing of 2115, each failing the same at ebb48969), not traced yet: a lone
soloist quieter than its band (seed 58), a deceptive cadence's chords off its scale (seed 38, section 2 at 112), a short
figure's chord held past its gate (seed 58 at 0), a drop's kick-out leaving a kick in its build (seed 1, the drop at
264), a genre's rhythm not moving a part's notes (`GenreTest`), a quieter section's tune on no softer sound
(`InstrumentSwitchByEnergyTest`), and a bass note off its section's scale (seed 39 at 240).

Run at 20801000000 on 14 December 2026 after the track editor's phase 0 (8 failing of 2120), and at 0 (4), traced the
same day: one older (a dominant leading into a diminished chord, seed 61, failing at 5ecb219b too, a key change's chain leading into a Locrian tonic, fixed since), two rules' songs
redrawn (a gated rootless chord and a drop after an intro, pinned again), three tests reading what their rule is not
about (a pedal held over a walk, a clap bound to the kick judged as the snare), a rule broken and fixed (a drop's
kick-out left a kick a line's landing struck, `TimelineEdits.Leave`), three samples widened (a plain fill's chinas, 12/8's
broken chords, Hip-hop's hook), and one rule broken, not fixed yet: a melody's note before a solo judged by the
reharmonisation as ending at the melody's next note, which the solo then rests, so that it rings into a substitute
(`ANoteHeldIntoASubstitute_FitsIt`, seed 8 at 353.6, offset 0); the fix, a melody's last note before a solo ended at the
solo's start, changes songs.

Run at 20804000000 on 17 December 2026 after the track editor's phase 2e (6 failing of 2185), each failing at c8f0c1a5 too,
not traced yet: a suspension's first step not sounded by the chords (seed 37 at 28) and a suspension's bass off its scale
(seed 28 at 177.2, `SuspensionTest`), an appearance's take moving an appearance before it (seed 32, appearance 6,
`AppearanceEditTest`), a restated motif not found (`SoloTest.ARestatedMotif_IsDisplacedNowAndThen_SilentBeforeIt`), a
country walk-up into a line that has no walk (seed 20, `WalkUpTest`), and a polymeter section under a solo losing its
figure (seed 38 appearance 1, `SoloWalkTest`).

Run at 20805000000 on 18 December 2026 after the track editor's phase 3b E4: four tests that met songs they could not
handle fixed (a clap doubling a lead outside the snare cycle, a droning riff's single notes, the deceptive cadence's
sample widened to 128 songs, a chords set on the first section stopping a later section's loop), each failing at 03cd6548
too but the last; left, failing at 03cd6548 too: a letter's take told not applied though it changed the song, its redraw
leaving the part silent in that section, its B bars emptied with its A bars, not understood yet (seed 3, the
counter-melody's letter 0 in section 3, `TakeTest.ALettersTake_DrawsThatLettersBarPatternsAgain_AndNoOther`;
`SongDecisions.LetterNotPlayed` judges the section with the take in it). Untold: a set on the first section that stops a
later section looping, its own set then refused there (the reverse is told). Heard as built: a clap bound to a drum
outside the snare group plays its lead's backbeat beside a snare playing a polymeter's cycle.
A rule older than 3b's meter: in a breakdown the riff's power chords leave the scale (about 40 of 96 songs of a genre
always breaking down, 4/4 among them, nothing set: seed 65 the riff at 309 off its scale; seed 0 at offset 0, the bridge
set 3/4, a D-A power chord over a B-flat chord); the meter's tests keep the breakdown's riff notes out of the scale rule. On 19 December (offset 20806000000) eight failed at e3f15e4f too: five tests that could not meet the day's songs fixed (a solo's run anchored on a bare fifth's notes, a push moving a phrase's last chord onto the clave, a solo keeping the push out of a polymeter set's case, a driven riff's twin sounding its harmonics, a waltz of rounding only); left, each an engine bug whose fix changes songs: a key-change chain stopping at an applied dominant that leads into the chain's diminished chord (seed 32, 798 to 805), the hook intro quoting the chorus's notes rung past its own bar so its last bar strikes a pitch still ringing (seed 15 at 10), a suspension's first step not sounded by the chords after realization though `Suspend` found it heard (seed 12, 504), and a solo's run turning at its range's fold at a cell's start (seed 54 at 701.25); `Groove.Waltz` a waltz of any early above 0, a rounding residue too.

A page test failing now and then by its random song (14 December 2026): `HarmonyTest.TheKeyChordTempoAndMeter_AreShown_AndFollowASeek` needs three places away from a chord change and some songs have two; it wants a song of its own seed.

### Put off, with their reasons

Each taken up when its reason no longer holds or listening asks:

- **The heavy genres' low tuning** (19 October 2026): Metal, Djent and Nu metal tuned to B0 or a drop A, a five-string
  bass's floor, as a genre's choice; every bass's floor is E1 (`InstrumentRanges`, kept by `Realizer.RangeOf` since 27
  October 2026, 8% of its notes below it before), and a range by genre is a mechanism of its own.

- **The false ending** (#372): the band hitting the home chord, a beat or two of silence, the drums counting back in;
  its hit a harmony edit before `Realizer`, for a gimmick that wears thin, rare even where it plays.
- **The tape stop** (#358): every pitched part bending down an octave over a slowing tempo into a drop or as the
  ending; a tempo map and every channel's bends together, the most cost for the least.
- **Two toms at once:** a drum note's sound a list (`StateKinds.ArticulationIndex` one now, the toms one track), a
  render change, until listening asks for the weight (*Fills and lines*).
- **A riff's dissonant stabs** (Nu metal, measured twice): its ♭2 and ♭5 already 3% of its chugging notes off the beat,
  and leaning the riff scale left it at 3%; a stab palette leaning to them, the scale rule weighed against a chromatic
  stab, first asked as a question.
- **The bar patterns' finest note by the tempo:** a shortest note in seconds lets 32nds through at slow tempos and
  moves every pattern bouncing off the cap (`ResolvedRhythm.Of`); taken up with rolls splintering into 32nds.
- **Interlocking parts** (Funk): the rhythm part striking where the chords do not; the rhythm part is no figure's
  player and would need its turn after the chords'.
- **The punk beat's offset kick,** until a transcription confirms where it falls.
- **The cymbal choke before a stop,** with the crash the ensemble hits want, left to listening.
- **The press roll into a solo,** a fill of its own kind before a soloed section.
- **The echo on a chord stab,** with the dub techno preset that wants it.
- **A part's own swing** (the ride harder than the soloist): the render's one swing for every part of a song.
- **The ♭vi turned minor and the diminished seventh's roots** (Black metal): a chord's scale never moves the key's
  own tonic; should listening miss them beside the minor mediant.
- **The melody's fanfare run into a section:** a sung melody is reshaped after the lines, no note finer than an 8th, so
  a run's 16ths collapse; to build with a run kept from the singing.
- **The post-chorus quoting its chorus's chords and second half:** the hook intro's quote carried to a section, which
  every stage then treats as its source.
- **A power metal preset** (the owner's choice), and every new preset until the owner asks: psytrance, dub, Celtic
  and bluegrass are built; jazz-rock, darksynth, pop punk and the acoustic rock ballad as the mood leaves them;
  later, by listening, Latin jazz, modern pop, ska punk, epic trailer, G-funk, tavern, alternative, drill'n'bass,
  groove metal, delta blues, big band, dub techno, drill, a Renaissance preset and a piano ballad. Not planned:
  symphonic black metal, gothic metal.
- **A together harmony moved by whole octaves** (P3, the review of 22 October 2026, #118): soloists trading play
  each their own line since, in their own vocabulary and range (`TradingSoloists_PlayTheirOwnLines_NoRunBrokenByAnOctave`,
  Thrash's riff turns breaking runs by an octave before); a solo together still plays its second part's harmony on the
  first's line, each note folded into the part's range alone, so that a run crossing the range's edge leaps an octave
  in its middle, Symphonic's harmonised solos the most (89 of its 127 solos of several parts together). First how often
  a together run breaks so, then the harmony moved by the octaves that fit the most of the line into the range, which
  needs the line's pitches as placed in the first's range.

### Left of the built plans

What the plans of 8 to 15 October 2026 left, each by listening unless said:

- **The mood's ends** (built 17 October 2026, heard in the sixth round): Jazz, Jazz-funk, Bossa nova, Funk and Fusion
  short of 20 points of major chords between their darkness's ends, their shapes' thirds read as major or minor alone;
  the exotic scales' darkness (harmonic minor, Phrygian dominant, whole tone) set by rule, to check by ear; the sound by
  darkness (a filter closed the darker, a longer room, a lower voicing) only if a genre's ends are not told apart.

- **The inner line** (`darkjazz-inner-line` heard better, 18 October 2026, and "might be good for other genres"): it
  plays at the songs' 0-15-30 in every genre naming no harmony devices, Pop, Rock and Cinematic piano among them, at
  Dark jazz's 20-50-60 and Bossa nova's and Soul's 20-30-40; raised where listening asks. On chords broken into an
  arpeggio (Dark jazz's seed S, its vibraphone) the line was not told apart from none: kept to struck chords if
  listening asks again.

- **Phrases:** a genre's section lengths named in bars of four (`bars16`) play their patterns as often whatever the
  phrase, so a section of "16 bars" in threes has 12; an intro's window of four bars, which a first section in threes
  does not end a phrase with.
- **The review of 10 October's open findings** (`reviews/2026-10-10.md`): the chance shapes' per-section shares, the
  outro's and a kept tempo's shaped (110); a preset's copy of the songs' amounts written as "own" (467), should the
  copies drift.
- **A section's form:** a calm section's bass held on its roots; a fill or a fade into it; Heavy metal's and Rock's
  calm; Black metal's drone, its picking repeating a note.
- **The metal family:** a slap bass in Nu metal's quiet sections alone; Doom's slow ♭3–4–♭5 motion heard as a blues
  lick or not, and a held or bent ♭5; a melody spoken rather than sung (repeated notes, a range of a fifth), with *A
  melody sung rather than played*.
- **The researched idioms not built:** the bass gallop; Metal's plagal motion (low confidence); tempos
  over 240; parts muted in and out on a loop; a long instrumental stretch before the first vocal; stoner doom's pentatonic
  riff (its wah not, the metal genres playing none); the octave whammy squeal; a china on a cell's start; a kick moved off the snare; House's offbeat bass
  and congas; darksynth's split of Synthwave; IDM's vignettes (a one-minute song as one section); a bass note pushed a
  16th early; a wah on the bass; the bass playing the head while a synth takes the bass line; a meter laid over another;
  the triangle's bass (General MIDI has none); sonata form's recapitulation; a drum part with no steady pulse; a
  whole-piece swell in register; the kill-switch stutter; a tresillo bass arpeggio with chromatic walk-ups; Jazz-funk's
  two strands along its conventionality.
- **Devices' leftovers:** the ostinato's clash on a strong beat kept at the wild end; a genre's figure for a section's
  muting (ska punk's choruses); two soloists trading still rare (Thrash 6% of its pitched solos, Jazz 15%), as few
  songs have two parts free; the carrier's broken chords in even, short 8ths under the echo cascade; 8-bar blues
  patterns left free.
- **Guarded, built only if listening asks:** the brushes' swirl keeping time (Dark jazz), if the ride's taps are heard
  too busy; turntable scratches (Lyrical guitar), if both soundfonts sound them; legato slides, if a slide is heard as a
  stutter.

### Conventionality

- **A song's length, the rest:** a short length runs long, 16% of the songs given a minute and 19% of those given two
  past 15% over (`SongLengthReportTest`), the intro's bars taken in (`SongFormGenerator.IntroDuration`) but an intro
  section, an outro or the ending's bars adding what the length leans no draw of; their chances leaned by the length
  as the form's are, should it matter. Long songs, ten minutes, are free forms seven times in ten, as no form reaches
  them: heard as rambling? Solos filling a long length rather than more parts, if so.
- **Listening to the drum solos' players:** a soloist is drawn among the kit's drummer and the percussion drums of two
  sounds or more by the kit's share, the kit's alone at the plain end of the groove facet and less the wilder
  (`DrumSolos.KitShare`, 1, 0.7 and 0.3), so that in the wild songs with percussion a percussion drum solos in 60% of the
  drum solos and without the kit in 60% (`DrumSoloTest.Report`, 40 solos, 29 November 2026); the kit's share at the wild
  end raised, should listening miss the drummer. A player's
  turn traded away rests, its feet aside. A hi-hat's foot on the backbeats under the kit's solo only if listening asks
  for it, a pattern of its own.
- **More modes for the wild end** and **a song's own coherence,** how far its facets stray from its base, by the same
  rule (`ByConvention`), should the wild end sound samey or a song incoherent.
- **The plain end's rigidity,** to tune by listening: no change of feel, triplet fills included, every bar of a plain
  song at the same density.

### Form and sections

- **A polymeter's bar giving way to its riff** (P3, the frame a power of two of bars done 11 October 2026,
  `Polymeter.Frames`, 4 bars 43%, 8 23%, 16 8% and 32 7% of the polymeters, Djent's leaned to 8 and 16, not told
  apart by listening, `djent-frame`): a section's last bar cut short or drawn out by the cycle's leftover, so that the riff ends its
  cycle with the section and the next starts on it, should listening ask.
- **Breakdowns beyond Djent, the rest** (P3, Punk's done 11 October 2026, 20% of its songs, heard
  and kept, `punk-breakdown`): more of Nu metal's, and a breakdown in a verse or before the last chorus beside the bridge,
  should listening want more.
- **Ghost notes beyond the backbeat** (P3): Funk, Soul, Fusion, Blues, Hip hop, Rock, Disco, Drum and bass, Reggae and
  Ska ghost on a backbeat's snare (`Ghosts`), Drum and bass fewer (`ghostNotes`, heard and kept as *dnb-few-ghosts*); a jazz drummer's comping on the snare and Latin's
  timbales are idioms of their own, a snare off the backbeat role and a kit without one, which ghosts do not reach.
- **The energy's recurrence** counts a section's appearances, not its plays: should long sections sound too quiet.
- **The chords and the bass,** which follow the energy weakly, should choruses not sound fuller; the melody sings a
  section's energy over the song's in its range's place (`MelodyLayers.EnergyRegister`), the chorus 2.6 semitones over
  the verse, higher in 61% of the songs.
- **The band's devices, the rest** (P3, each an edit after assembly among the stages, as stop time and pushes are):
  stop time's hits added where a part rests on the downbeat; a backing figure that recurs through the song.
- **Call and response, the rest** (P3, `call-response` heard and kept 11 October 2026, 5 of 7): the answer recurring as its bar
  patterns do by the scheme's letters, with the recurring backing figure. Built: a verse's melody singing each phrase's
  first half and the riff answering in the second, or the counter-melody's own line where no riff plays, a phrase none
  answers left whole (heard 11 October 2026: a cut melody with nothing answering it); the parts doubling a part cut
  with it (`CallAndResponse`, after `Doubling`).
- **Harmony's devices, the rest** (P3): a ii–V into a chord but the home, which a chord's own scale makes part of; the
  line cliché rising (the fifth, its sharp, the sixth) beside its falling one (`InnerLines`), should
  listening ask.
- **A section's parts chosen as its drum kit is** (`DrumKitGenerator.SelectKit`), leading and colouring roles, where
  now each part rests on its own (`Arrangement`).
- **The drums' changes by an appearance's energy** (their colour, a drum's stroke), which are the section's as it was
  made.

### Expressive lines (proposed and reviewed by genre, 19 October 2026)

The melody, the solos and the riff read as not expressive enough: what each lacks where it is placed without regard to
what it plays over, proposed from the code and reviewed against every preset's conventions, none measured yet. Each to
be measured before it is built, the share it moves with it on and off, and each a rule leaning by a facet that exists, a
genre's amount its data, never a device of its own. In order: the rest, each by what listening to the built ones says
(built 19 October 2026: a run landing on the change, its first note over a new chord the chord's 45-51% to 67-79%; an
own solo's highest note at its climax, in its first fifth 36% to 11%; the lines' phrase arc by the genre's evenness; a
melody phrase's last note falling away, 1.4 to 4.6 velocity steps under its middle; a melody swelling only into its held
phrase ends, on a sound that holds; the swell's amount, 0.12, left to listening; built 20 October: a riff's turnaround, its last beat walking into its next cycle; a
riff's power chords leaning to the louder sections, Rock's 61% to 72% of them; a melody's later letter on its first's
rhythm, 10% to 25% of its bars).

Solos:

- **A run landing on the change, the rest** (P3, to be heard again; built 19 October 2026, a run's first note over a
  new chord the chord's 45-51% to 67-79%, not told apart from a run that ignores the change in the ninth round): the
  run aimed into its landing, its last notes before the change leading to it by step, as a player plans a line to
  arrive, rather than leaping onto it at the change; the third or the seventh preferred over the nearest note, the
  root sounding too often; the enclosure, a step above and below and onto it, Jazz's; asked again once built.
- **A phrase answered whole** (P3, folded into `SoloLines.MotifChance` rather than beside it): a phrase opens on the
  phrase before's first cell a step away, not its rhythm. The motif as the phrase before's first segments, from its
  first cell to all but its last gesture, re-placed over the new chords by scale step, a question away from home
  answered by one that comes home: a blues soloist's lick played again over the IV, Rock's, Country's and Funk's
  riffing solos. A shred solo's (Metal's wild end) seldom, the answer's length leaning short at the wild end, as a
  repeat there sounds a loop.
- **Chromatic passing notes** (P3, with a genre's amount): every solo note is the chord's scale's. A weak note
  between two scale notes a whole step apart the semitone between them, by the melody facet, never at the plain end;
  Jazz's, the Blues', Fusion's and the metal genres' (whose riffs already take a chromatic scale, `riffScale`), never
  Celtic's, Medieval's, Bluegrass's, Folk's, Ambient's or Dungeon synth's, so a genre's pool or chance, not the facet
  alone, which would hand a wild Celtic song chromatic runs. The melody's and the counter-melody's lines the same rule,
  which go chromatic now only by `LineScale.Chromatic`. First tried as the soloist's weak notes taking the section's
  line scale (`LineScales`), which the genres pool already; built as a rule only if that is too narrow, a pentatonic
  line scale having fewer notes, not more.
- **A run's rhythm mixed within a beat** (P3, a report first): a run going on already draws its speed afresh every
  segment of one to four beats (`SoloLines.Plan`), 16ths into sextuplets into 8ths, but `SoloLines.Positions` spaces a
  segment's notes evenly, so no dotted 8th and 16th, no 8th and two 16ths, no triplet into 8ths, no off-beat note held
  over the bar line. A lick's or a run's cell drawing a rhythm within its beat from a few, as the riff's gallop and its
  reverse are, the swung and triplet feels leaning it, a genre's data keeping Metal's shred and Celtic's and Bluegrass's
  fiddle runs even, the dotted and triplet licks Jazz's, the Blues' and Country's. One function's change, not
  *Segments in any pattern* (*Parked*), whose mixed feels are a groove's. Measured first: how often a run's speed
  changes within it, and how varied its onsets' spacing within a beat is, should the segments' speeds already be
  enough.

The melody:

- **A melody's sequence, the rest** (P3, to be heard again; built 20 October 2026, a later letter's bar on the first
  bar's rhythm 10% to 25%, not told apart in the ninth round, its letters' bars sharing their rhythm already): a
  whole line's rhythm and shape carried a step higher or lower, as a sequence is, rather than one bar's rhythm alone;
  asked again once built.
- **A section's phrases building** (P3, a genre's choice): every phrase peaks at `MelodyLayers.PeakRegister` and a
  section's phrases repeat the first's shape (`PhraseScheme.Across`). A section's last phrase peaking a few semitones
  over the others and ending on its goal: Pop's, the Power ballad's, Soul's, Synthwave's, Symphonic metal's choruses,
  Celtic's B part. Against the loops, Trap's, Hip-hop's, Techno's, Trance's and House's, whose repeat is the point, so a
  genre's chance with the songs' own as the default. A hooked chorus's last phrase would move its hook up as an echo
  does, to be heard. The song's highest note kept for its choruses cut: `MelodyLayers.EnergyRegister` lifts the loudest
  section already, which a Jazz head or a Celtic tune with no chorus reads as well; measured before anything is added.
- **A note's length by its place** (P3): legato is a part's (`Articulations.LegatoChance`). A line's repeated notes a
  little detached, the note before a leap or a rest shortened, an edit at render, drawing nothing; a legato part's and
  a let-ring part's left as they are but for repeated notes, which a singer separates (the sung genres' melody legato
  in 96% of notes, `SungMelodyReportTest`). Funk's, Ska's, Reggae's, Country's, Bluegrass's and Celtic's lines the
  most, a Jazz line's long-short 8ths the swing's.

The riff:

- **The riff's uses** (the plan of 20 October 2026, in its order): the song's riff, built on 19 and 20 October as one
  section's riff copied into the others and each note re-fitted to their chords, was reverted unheard, as listening
  found its copies no riff at all (song 1 of `song-riff`: its riff made in an intro that rests it, the chorus and the
  bridge sharing two onsets a bar) and no convention moves a riff that way. How the riff genres use a riff: a riff of
  each section, played again as the section comes back (built); one riff section returning as the intro, after a
  chorus, before the solo and as the outro, its riff the song's hook where no chorus sings one (form, missing); the
  verse over the main riff, its melody added, the chorus breaking away (missing); one riff for the whole song, the
  sections told apart by their arrangement alone, a funk vamp's, a boogie's, Techno's, House's, a hip-hop loop's, a
  drone's (`loop` replays the first section's chords but draws each section's riff anew); the riff moved with its
  chords as a shape, a blues riff on the I, the IV and the V (*A riff moved as a shape*); its last bar varied or turned
  round, answering the voice, doubled, in stop time, alone first, against the bar and under a solo (built); the main
  riff halved in a breakdown, and an ostinato kept while its filter and layers change (later, by listening). Three
  mechanisms, not one a use: a section that recurs, a riff that brings its chords, a riff moved as a shape.
  Measured on 20 October (`RiffRepeatReportTest`): a section's riff as it comes back keeps its first appearance's
  onsets in 90% of bars and its notes in 67% (Metal 69%, Thrash 77%, the Blues 93%), 93% over the same chords and key,
  the rest bars whose harmony a later appearance changes on purpose, reharmonised, lifted or shifted, improvisation and
  a phrase's fresh start nearly none of it; so a riff section that returns plays its riff again as it was.
  Built on 20 October: a loop's riff and bass, a section on the first's chords playing its riff and bass as the first
  made them, their devices and figures with them (`GeneratedSection.LinesFrom`), the first's rhythm in 62% of their
  bars against 16% of the other sections' (Techno, the Blues, Dub); short of all, as a figure answering the kick, Techno's
  offbeat bass, plays the bass's own rhythm where the section's kick rests, which listening may want kept.
  Built on 21 October: a riff section (`riffSection`, the riff presets' 20-30-20 to Thrash's 60-60-50), a song in one
  of the forms opening on its intro and playing it again after a chorus a verse follows and to close, in 10 to 29 of 64
  songs of each, its riff heard in 70-95% of its appearances (Punk's 34%, a third of its songs riffless), the songs a few
  seconds longer. Left: a riff section before the solo; the last chorus played twice in such a song, whose repeat is
  its last section's; its riff kept through it, should a riff section without one be heard.
  And the verse over the riff (`riffSection.verses`): a verse of a song that opens on an intro looping the intro, its
  chords, riff and bass, the melody over them, the chorus its own; in 6 to 10 sections of 64 songs of Rock, Metal and
  Thrash, as few songs open on an intro, the intro's riff's rhythm kept in all of Metal's and Thrash's bars.
  The riff moved as a shape, the plan's last, tried and put off (below).
- **A riff's turnaround, the rest** (P3, by listening; built 20 October 2026 as a walk of its cycle's last beat into
  the next, one restart in seven): a bar varied as A′ was measured not heard as one, its last bar opening as its
  first 31% to 32%, as a varied repeat draws its cycles afresh throughout; a turnaround that keeps the bar's first half
  and changes its second, should the walk alone sound too slight.
- **A riff moved as a shape** (P4, tried and put off 21 October 2026): a hooked bar's notes moved by its chord's root
  in semitones over a chord shaped as its first bar's, its first's notes kept where they fit otherwise, kept its
  contour over another chord in 49% of bars against 55% without, and its intervals 36% against 41% (Metal, Punk, the
  Blues, 64 songs each, `RiffHookReportTest`): a riff's notes are placed as scale steps over their chord's root already,
  so that it moves with its chords, and the hook's kept notes are what hold it; moved, only the notes over a chord of
  its first's kind move, not the bar's landings, and the figure breaks. Again only as the whole bar moved together, its
  landings with it, should listening hear a riff over the IV that is not the riff. As planned: a hooked riff over
  another chord keeps its scale steps from the root (`Line`'s echoes). Its shape kept in semitones, as a hand moves it up the neck or a sequencer transposes it,
  taking the chord's colour, a ♭VI's shape over ♭VI: the metal genres', Doom's creeping half steps, Punk's, Rock's in
  power chords, a blues riff moved to the IV and the V, and a Techno, Trance or Psytrance sequence transposed. Only
  where the chords play no third, power chords or a sus, as a shape's minor third over a major triad clashes; never
  Latin's montuno, Disco's strings or a Jazz riff, which follow the chord's notes.
- **A riff's home note** (P3, a genre's share): a pedal is a chug's or a drone's alone (`Line.PlaceOnPedal`,
  `Line.PedalShare`). A riff's cycle starting on its chord's lowest root and its weak notes leaning back to it by a
  share, of which the chug's and the drone's pedals are the ends rather than cases. The metal genres', Rock's, Punk's,
  Funk's, the Blues' and Psytrance's riffs live on it; Ska's and Disco's horn and string riffs, Latin's montuno, Black
  metal's tremolo lines and a Jazz riff do not, so the share is a genre's, the facet leaning it, not the facet alone,
  which would root a plain Disco riff like a bass. Measured by the riff's notes on the root and its cycles starting
  there.
- **A riff's accents by its figure** (P3, its loudness alone): its loudness follows the beat's rank and a phrase arc of
  0.1. The notes that start its figure or fall off the beat louder, the rest softer, relative to the riff's own notes
  so that Reggae's and Ska's offbeat riffs keep a contrast; Funk's and Techno's an acid line's accents. The muting cut:
  a funk guitar's dead notes are `deadNotes`', a chug's its own, and General MIDI's muted guitar cannot chug.
- **A riff's rhythm** (P4, a report first): the riff's rhythm is the pattern generator's, a little fuller
  (`RiffLayers.Fullness`), and the riff a figure's player (`Figures`: the gallop and its reverse). Its rests,
  off-beat onsets and pushes measured against the bass's, the figures' sections apart; a lean of its own only if the
  rest comes out a bass line's, Funk's and Nu metal's syncopation the measure.

Their code, as planned and reviewed on 19 October 2026 (each item's numbers to its commit):

- **The answer:** in `SoloLines.Plan`, which the drum solos plan by too (`DrumSolos`), so a drum phrase answered as
  well or the answer the pitched solo's alone, decided in the step; the motif's draws moved there from `motifs`, on
  purpose. Its notes the source's pitches kept, as a blues player plays the same lick over the IV, a strong note
  missing the chord moved to its nearest; the motif's step a variant of it.
- **The passing notes:** after the landing. A run's notes on a beat the chord's scale's, its notes between the line
  scale's the melody's state carries (`CompositionStateKinds.LineScale`, `LineScales.Classes`), written as a scale step
  and its `Alteration`, as `Line` does with the melody's strong and weak beats; not the scale swapped whole, which at
  a chromatic line scale would put a chromatic note on the beat.
- **The building phrases:** `MelodyLayers.GenerateContour` over the pattern's phrases (`BarStateGenerator`), its
  last lifted, its echoes rising with it as a sequence; the goal's chance 1 at its end; a hooked chorus heard first.
- **The shape** (tried 21 October 2026, *A riff moved as a shape*): an echo's semitones from its root kept, written
  with its `Alteration`; over a chord shaped as its first's rather than only one with no third; the twin's third
  (`LineDoubling`) moved as the shape, a fixed interval, where the riff is.
- **The home note:** `Line.PedalShare` a state of the track's, the chugs' 0.7, another riff's a genre's share well
  under it; the riff's chord's first note landing on its root by the same share (its `landings`, `Free` now), as the
  bass's does.
- **The note lengths:** in `Articulations.Apply`, the stage after the notes that sets legato already, not a stage of
  its own; never a palm-muted note, a solo's release or a bent note.
- **The riff's accents:** `LineProfile.FigureAccent`, the riff's notes after a rest or held off the beat over its
  others; none on a chugging riff, whose accents are open already.
- **New genre choices** (`riff.shape`, the home share, `phrases.build`, the soloist's beat figures): the
  songs' own by default, set only in the genres the review names, as each is a choice for the editor and data for 47
  presets; every share well under 1, so that the heavy genres, which gain most of the riff's items at once, keep riffs
  unlike each other.

### Fills and lines

- **The melody's motif developed, the rest** (P3): the inversion cut in the review of 11 October 2026, heard on 8 October
  as hard to notice and worse in 5 of 6 Pop songs; a figure displaced by an 8th or its rhythm stretched, development a
  listener can follow, to try in its place and be heard; a later letter on its first's rhythm built
  (`PhraseScheme.Borrowed`, 20 October 2026).
- **Two toms at once** (P3, put off 10 October 2026, again with the cascade): a drum note's sound a list of
  articulations (`StateKinds.ArticulationIndex` now one, `TimelineEdits.Hit` replacing a hit at its place, the toms one
  track), so that a fill's wide window or a cascade's accent strikes a far pair of toms together, a rack and the floor;
  the cascade built without it, should listening ask for the weight.
- **Filling the melody's gaps before a chord change within a phrase,** should they sound empty now that the solo part
  answers.
- **The lift beyond the cues:** the chords' rhythm doubling, a part of the next section coming in early, should the
  crescendo and the drums' cues not lift.

### Instruments and expression

- **A song's drum stroke by its energy** (P3, by listening, October 2026): a genre leaning the open hi-hat as a stroke
  washes its loud sections more than its quiet ones only where a section draws the stroke anew; the song's own stroke is
  drawn with no energy lean, so Rock's quiet sections ride the open hi-hat in 11% of them against 17% of its loud ones
  (Punk's 5% against 25%). Should a quiet verse's wash be heard, the song's stroke leaned as a section's is.
- **A held riff restruck outside a gate** (P3, by listening): a decaying chord is struck again on its bar lines only
  where the gate holds it (`GatedChords.Hold`); a rock band's riff held over a bar restruck the same way, should a held
  guitar chord dying out be heard elsewhere.
- **A band leaning into a big entrance** (P3, deferred from the dive, October 2026; the dive itself heard as a launch):
  the tempo easing a little over the last bar before a louder section now and then, a ritardando back to tempo on its
  downbeat, where a riff dives into it. The tempo is decided before the notes (`SectionTempo`) and the dive after them
  (`Expression`), so the dive's section would be decided with the tempo.
- **The funk family's swell** (P3, the owner's question of 29 October 2026): Funk, Funk rock, Jazz funk and Disco name
  no `effects`, so a held electric piano's or clavinet's chord swells in where the song's parts do (the songs' own
  swell 0-35-100; Soul's 20-30-50), its attack lost as the bass's was (`funk-slap`, a bass never swelling since). Their own effects
  pool, the swell low, a pad's strings swelling still (`PadSwellChance`), each pool's other effects named whole.
- **The playing following the articulation** (P3; palm-muted chugs done): octaves popped in slap, short notes muted,
  without which an articulation is only another sound.
- **Plain doubling,** a part doubling another in unison, now that the parts play by their pocket (`Pocket`): the
  melody by the counter-melody built (`doubling.unison`, *Jazz metal*), the riff by the rhythm part before it; others as
  a genre asks.
- **A chord's notes within its instrument's range** (P3): a line's range is cut to its instrument's (`Realizer.RangeOf`,
  27 October 2026), a chord's still voiced in whole octaves (`FitChordIntoRange`), 1% of the chords' notes outside
  their instrument's range (`RegisterReportTest`), a guitar's below its low E; the voicing's octaves cut the same way.
- **A motif stretched,** its rhythm doubled, beside moved and inverted (`Soloist.MotifInversion`), should listening ask.
- **A solo's runs in fives and sevens,** a fusion player's grouping, which the feels give a whole part but perhaps not
  a run; if not, a case of segments in any pattern (see *Parked*), not a mechanism of its own.
- **Legato slides** (P3, a case of legato): a slide strikes its note anew, where a player's note before goes on
  sounding into the next; holding the note before into the slide and leaving the next unstruck edits two notes at
  render. Built if the struck slide sounds like a stutter.
- **A filter drawn over time** (P3, if a wobble's restart on every note is heard): a part's brightness drawn through
  its rests rather than while its notes sound, and the filter's shapes a vocabulary as data anchored where they mean
  something; the part's one curve now adds its tone and a filter's closing note by note (`ExpressionRender`).
- **Drum solos, the rest** (P3, by listening; the plan of October 2026 built, `drum-solo` heard better): a samba's or
  a baião's kick and a timbales player's cascara as its feet; its flams; a motif augmented or diminished; a timbales'
  abanico, the quote of the groove ghosted in Funk, and an IDM's drill of ratchets, each a gesture of its own.
- **A drum's pocket by its section's role** (P3, if a section's change of role is heard): the timing takes a drum's
  offset by its role in the song's groove (`Pocket.OffsetOf`), not a section's, which may move a ride to the time.

### Scales and chords

- **Free chords, the rest** (P3): a chord moved by semitones (`StateKinds.ChordShift`), planing (`Planing`) and a
  chord's own scale on its root (`ChordScaleKind.Own`) are built. Left: planing choosing the next chord by the voice
  leader's least move among free shapes, should it sound mechanical. Its uses past these: a fusion genre, a long-lined guitar player's, its harmony and
  lines as a genre's data (free chords, melodic minor, octatonic and whole-tone line scales, leaping, stretched
  voicings, swells, odd meters); not its tone, which General MIDI has not, its long legato soloing, which the solo's
  gestures (licks, runs, held notes) are not built for, its drumming and its melodic bass, gaps of their own.
- **A section holding its spacing** rather than the voice leader drawing it anew a chord, should a spread chord's
  (`ChordVoicing`, "Spread") neighbours sound close; first whether the spread earns its place, heard in 0% to 2.6% of
  the wildest songs' chords, in no song to one of 64, as the instrument and register pull it back (#222).
- **Approach chords, the rest** (P3): turnarounds, passing chords, a chord solo's planed approaches, chromatic passing
  chords from above and a later appearance reharmonised are built. A plain song is never reharmonised, by any of them,
  the songs' chance 0 at the plain end; a preset's may be above it, as Soul's and Bossa nova's turnarounds. Passing chords of a genre's kinds are built too (`PassingChords.Kinds`): the
  tritone substitute, a half-diminished chord a semitone below, the next a semitone above or below. Left: a ii–V into a
  chord but the home, two chords passing where one does now; a chord solo's approaches on the strong beats at the wild
  end, and the dominant as its approach; the tritone substitute for a progression's own V7 in a reharmonised
  appearance. Today a chord solo stacks the band's chord or planes its shape, never another chord.
- **A melody in block harmony, the rest** (P3; `block` heard and kept, 9 October 2026): a block is the counter-melody
  stacking its chord's notes under its harmony note (`LineDoubling.BlockChance`, Soul's and Funk's 60%, Ska's and
  Latin's 50% of their harmonised sections), its passing notes alone, three voices on 56% of the notes struck with the
  melody, the melody on top 86%. Left: its passing notes harmonised too, a diminished chord or the scale's in parallel,
  should the two-voice passing notes sound thin; Jazz's soli, four voices close, which no part is free to play; the pad
  as a voice, which plays chords, not lines, and sat over the melody 81% of the time when tried.
- **Roots off the scale, the rest** (P3; `own-modes` heard and kept, 9 October 2026): a planed section's chords each in a mode
  of its own, major or minor as it makes them (`Planing.ModesChance`, `ChordScales.Planed`), the modes weighed by the
  progression facet and a genre's pool (`ChordScales.OwnModes`, `ownMode`: Fusion's Lydian, Dorian and melodic minor 82%,
  Phrygian 3%), Fusion's 72% of its planed sections, a chord's mode changing on 78% of the moves. The melody over
  planed chords is placed by where it aims, not moved with them: across a change it moves as the root does 24% of the
  time, against 14% elsewhere, and keeps its note 8% against 11% (`PlaningTest.ReportTheMelodyAcrossPlanedChanges`,
  Fusion's and Jazz's 128 songs). A mode chosen to keep a note of the chord before was tried and let go of (9 October
  2026): 38% of the planed moves keep one as drawn, a lean of odds 2 made it 42%, of 4 45%, and always the mode keeping
  the most 50%, as a move of a semitone or a whole step keeps no note whatever the qualities, the moves deciding it
  (`Planing.Moves`), which favour small steps so that the voices slide. Should the modes be heard as aimless, the move
  is the lever, a planed chord's move drawn with its mode, or a chord keeping the mode of the one before now and then;
  symmetric cycles (major or minor thirds) left out, Planing's moves holding minor thirds already.

### Tooling and tests

- **.NET 11** (built on 10 November 2026, `31b398ba`): every project on `net11.0` and C# 15, the SDK pinned in
  `global.json`, the scripts reading the CLI's target from its project. Its one change to the songs, 59 of 256 and 95
  of 463 others: `Math.Round(x, digits)` rounds the double as it is rather than scaled by a power of ten, so that a
  midpoint such as 0.0965 to three digits is 0.097 where it was 0.096, a bend's rise (`Expression`, in milliseconds)
  and a mix filter's step (`MixFilter`, in thousandths) moved by one; checked by those three made to scale and round,
  every song then as before. The songs made faster (719 in about 17 s from 21 to 25 s) and the suite (9m51s from
  10m24s to 12m25s). The MSBuild server is on by default from the .NET 11 SDK: the scripts pass
  `--disable-build-servers` and shut it down, a bare `dotnet build` leaving one running. The deploy (11 November) builds and publishes with no server too, and
  compiles its own assemblies ahead of time rather than a composite with the runtime's, whose .NET 11 writer needed 10 GB:
  a first song on one core 1.2 s against the composite's 1.0 s, 56 MB to send rather than 140; on the VPS a first song
  after a start about 3 s, then 0.7 to 1.1 s. Since (11 November) compiled ahead of time (Native AOT): `genres.json` read by the
  generated serializer, the endpoints' handlers generated in every build, the CLI, the core and the server
  `IsAotCompatible` with a trim or AOT warning an error (`Directory.Build.targets`); the deploy refusing where the CLI
  compiled the same way makes other songs than the tested build, and the page tests run against a published server
  where `RMG_PAGE_SERVER` names one (146 passing against it). On the VPS a first song after a start 0.5 s from 3, the
  next 0.4 to 0.8 s from 0.7 to 1.1, 36 MB sent from 57, 88 MB in memory. Not built, for listening time: a moment
  marked in listening mode (good or bad, its seed and place), its devices compared with the corpus's, as a beautiful
  moment led to the broken chords' pulse; and a texture report of every part's notes a chord, which tells a broken
  chord's two notes from a struck one's no better than the arpeggio's own report (`BrokenPulseTest.Report`) and has no
  targets to read it by. Since, each a step of its own: the projects'
  shared settings in one `Directory.Build.props`, TUnit 1.68 to 1.81 and Playwright 1.63 to 1.64; tiered PGO measured
  again and kept off (16 to 22 s against 24 to 28 s). Not done, not worth it: `IInstrumentTrack` as a `closed`
  hierarchy, which would spare one throwing arm (`Realizer`) of 38 places that test its kind, and
  `--maximum-failed-tests` in `test.sh`, which passes it through already and whose loop wants every failure.
- **A listening question's parts checked** (10 November 2026): a song's parts to listen to missed the device's own part
  four times in one session (the Celtic flute's solo on the banjo, `pop-melody-rests` at sections resting nothing, the
  Ballad's pulse under a solo sax, `pop-counter-melody` naming the melody), each found by the owner or by hand. A
  question naming the roles its device plays, and `ListeningQuestionsTest.Write` saying which of its songs name none of
  them, would find it before a round is deployed.
- **Plainer prose:** comments that say in a plain sentence what the code cannot, and commits' lines of about a hundred
  characters; CLAUDE.md's paragraph on conventionality as rules a test can check.
- **The server's figures read in full** (P4): the dashboard reads every song made in its window, nothing at hundreds a
  day and slow at the 200,000 a day the table keeps at most; then the spreads would be worked out a day at a time.
- **Tests that check less than their names** (P4, from the review of 9 October 2026; a breakdown's riff chugging and its
  kick on the riff's notes done 11 October 2026, and the solo's approach off the beat let go of, its player not told by its
  notes): the louder and quieter forms per appearance, both ways (with *A section's form*); each passing kind's shape
  (the tritone substitute's dominant, the half-diminished's whole step); the melody's joins at every pattern; the
  busyness reports' facets read from the trace; the MIDI file parsed for its program changes; the stages' hand-offs,
  each read after it is made.
- **The page's song as it was made** (P4, #328): the events, a rating, the link and a download's name read the settings
  the song on the page was made with, kept as it arrives and moved by a change of its mix alone, never by a change that
  remakes it before the remake arrives, or for good where it fails.
- **The fine-tune window's drag** (P4, #335): a range's band drawn again whole at every pointer move, a canvas rasterised
  and encoded each time; profiled on a phone first, then its edges alone while dragging and the shading on letting go.
- **Helpers the review of 16 October 2026 left** (P4): the chord span around a place, its start and its end, one
  helper over the common map's changes by binary search, each caller keeping its own clamp, in place of sixteen reads
  and seven spellings of the end (#111); a song's tracks and notes by a part, `Song.Tracks(role)` and `NotesOf(role)`,
  for the descriptions, the harmony and some 25 tests (#188); the articulation walk, which only the drums read, built for
  them alone, when the songs are redrawn for another reason, as it changes every song's draws (#100).
- **The page's tests of sound** (P4): the page tests drive asking for songs, not hearing them; playing, seeking, the
  MP3 export and the lock screen's controls are tried by hand, as are Safari and phones.
- **A faster suite** (P1, measured 29 October 2026): 1829 tests in 16m 43s on 12 cores, 11.3 of them busy throughout
  (sampled every 15 s, no tail), so the work, not the scheduling, is the cost. The tests made 33,972 songs through
  `TestCorpus` (and more through `GenerateSong` directly), a song 0.2-0.3 CPU-seconds, its render 5% of that and its
  trace nothing measurable. A song allocates 250 MB, 202 MB of it and 137 of its 220 ms in its decisions, sections and
  assembly before the first stage (`AllocationReportTest`). A third of the songs' time went to songs made again, the same
  seed with the same overrides (a preset's seed 0 up to 29 times), most of it across classes. The mood's leans, once
  searched by every candidate's name split anew (`Genre.AtMood` 41 s of 130), are looked up, the suite 13m 50s after
  (28% less CPU making 719 songs, the songs the same). The allocation after it is no cost to chase: a timeline profile
  of the 719 songs (69 GB allocated) found the collector 5.7 s and the songs' threads waiting on it 8.9 s of 230 s
  running, about 4%, and no place allocating more than 4% of the bytes. A corpus song's render is made when first read
  (13m 3s, 8,881 CPU-seconds against 9,394). A preset's songs kept do not fit: the suite peaks at 6.7 GB of its 8 without them, and of 10,075 preset
  songs asked through `TestCorpus`, 7,691 repeats (3,870 thread-seconds), kept at seeds under 64 ran out of memory,
  under 16 (784 songs) too, and held weakly saved 3.5%, the collector letting them go before they were asked again.
  Nor did a cache of the first 300 asked (simulated a third of their repeats' time) with the heap let to 85% of the 8 GB,
  not the runtime's 75%: 3% less CPU but 13m 30s, the heap peaking at 7.45 GB and the collector's pauses taking back
  what the songs saved (and a preset changed by `Without`, its id the same, served the preset's songs till fixed). The
  suite holds 6.0-6.6 GB from its fourth minute to its end, a plateau, half of it the plain corpus kept to its 1024th
  seed (`TestCorpus.Measure(1024)`): 2.9 GB, 2.85 MB a song, 3.2 GB rendered. That is the better cache already, its
  songs past 256 asked by 26 tests (some 11 times a song, a preset's 3), and letting them go would make some 12,800
  songs again. With the suite given 16 GB, the first 800 of a preset's songs asked are kept (`TestCorpus.Get`): 10m 53s
  against 12m 41s at 16 GB without them, 16% less CPU, peaking at 12.8 GB. A preset changed by `Without` keeps its id,
  so a preset's genre is known by the very object read from the list (`GenrePresets.IdOf`), never by its id.
  On a machine of 16 cores and 6 GB shared with other work (31 October 2026) the suite runs in 3 GB through `test.sh`,
  on all the cores but two and four tests at a time, its corpus keeping songs only in what a cap leaves beyond the
  tests' own work (`TestCorpus.SongsKept`), none in 3 GB: 12m 51s, peaking at 3.08 GB. Its tests at once, keeping
  nothing, ran out of 3 GB, as did four and two at a time while some 300 songs were held in tests' statics
  (`DrumSoloTest`'s 128 wild ones, `SongIntroTest`'s, `SongEndingTest`'s) and every 12/8 song kept; without them four
  passed in 3 GB, and in 2 ran out. The heap is let to 85% of the cap, not the runtime's 75%.
  Let go of: fewer songs per test (the accuracy asked to keep), stages skipped for tests that do not read them (the
  songs then not the songs), scheduling (the cores already busy), the trace off (nothing to save), a cache on disk
  across runs (every change to `Rmg.Core` invalidates it, and a song's serialisation is a project of its own), and tests
  merged to share a pass (a failure no longer names its rule).
- **Smaller songs** (P2, measured 29 October 2026): a song with its trace holds 2.89 MB, its notes 1.80, the state
  timeline from before the notes 0.71, its trace 0.58, its map 0.05. A song's 3,048 notes each keep a state map of some
  20 states, 59,787 states in all, 20,429 objects of 2,116 values, the maps 3,040 objects of 1,442 values; states compare
  exactly. The notes held 1.06 MB with their equal states one object, 0.72 with their equal maps one too, 0.29 with no
  states. The state maps are also a third of making a song: a probe of 719 songs (167 CPU-seconds unprobed) counted
  their building (`FromStates`, `MergeWith`, `Aggregate`, a filter) 34.5 s, 61.8 million calls and 9.7 GB, reading a
  value 23.5 s over 192 million, and the timelines' maps 14.1 s and 6.1 GB, some 60 s of 167 once the probe's own
  cost (25 s) is taken out, and 23% of the 69 GB allocated. A read is a binary search comparing kinds by name, names
  that share long beginnings ("Composition..."). A kind is now found by a number, a hash of its name (`IStateKind.Key`),
  a map and a timeline map ordering their kinds by it: 3.6% less CPU making the 719 songs (167.5 s against 174, the
  same songs), the suite 10m 29s. A profile of the running samples alone (dotnet-trace's thread time, the threads
  parked for the collector or the sampler left out) then put `StateMap.With` at 7.7%, three passes and a closure where
  one does: it is one pass now, 7% less CPU (153 s against 165), the suite 9m 43s. A genre choice's name is made once
  (`GenreChoices.Name`, its separators an array built on every call 4.3% of the running samples): 2.7% less over six
  pairs, the suite 9m 23s. Tried and let go: timelines put one after another merged by reading the one a position falls
  in (`StateTimeline.Merge`), no faster, `Unroll`'s share being the bars it generates as it reads them. The finalizer
  thread the profile put at 14% used 0.05 CPU-seconds by the threads' own counts (`/proc`), the sampler's error; the
  collector's threads used a fifth of the CPU (24.7 s of 122 at the run's 12th second), not the 4% the songs' threads
  waited on it, so allocation is worth its while. Allocation samples by site, then: a merge's positions gathered
  through a hash set (`StateTimeline.Merge`), a bar's length summed through an enumerator object (`Meter.Sixteenths`),
  an option looked up by a closure over the options (`GenreChoice`'s indexer, now a table beside the choice), and a
  chord snapped through a sorted set (`Realizer.SnapChordToScale`), each made plain, and a state map's search asking a
  state its key in one call (`IState.Key`): 61 GB allocated to 54, 5.5% less CPU (142.7 s against 151.1), the suite
  8m 40s. Left: the state maps' own arrays and states (the most of what is allocated, a fifth of it `IState[]`), and
  a state read, most of it rendering's twenty reads a note. The state maps are 12 of the 54 GB (arrays 6.8, states
  2.3, timelines of maps 1.6, maps 1.2), two sites the most: a note's state made by merging its own map with the
  timeline's read at it (`Realizer.NoteStates`: `ReadAt` a new map, `MergeWith` another and a state for each kind in
  both, some 40% of the arrays), and `With` copying a whole map to set one kind (some 19%). Counted over the 719 songs:
  of 192 million reads 122 million find no state of the kind; of 16.2 million `With`s 2.3 million set the value the
  map has, 6.2 million a default it lacks (no copy already), 6.6 million a kind it lacks; of 4.43 million note merges
  the timeline's map is the note before's in 2.78 million, the note's own map too in 62 thousand. Built since, each
  keeping the fingerprint and timed in pairs: `With` keeps the map where the value is the same (2.3 million copies of a map and a state): 1.8% less CPU over six
  pairs. The timeline's map is read once a span (`ToMappedEventTimeline`, `StateTimelineMap.GetStateMapAt` giving
  where it next changes): 3.7% less over six pairs, all six, the suite 8m 35s.
  Weighed and left: a map's kinds as a mask, a read of a kind whose bit is clear answering without a search (built,
  1.3% less CPU over twelve pairs, faster in eight, within their spread: a search costs little since a state gives its
  key itself); states aggregated without an array, a sum or a product folded from its seed as its function folds it
  (built, 0.8% less over six pairs, within their spread: its arrays some 1% of the bytes, the states it makes kept); a
  merge cached by its pair (the same pair 1.4% of the time); a note's kinds set together in `Expression.Apply` (an
  edit of its map, the kinds set kept in order and merged into the map once): built twice, a list sorted at the end
  and then an array kept in order, 1.5% and 1% slower over six pairs each, a note setting a few kinds where `With`
  copies its map in one pass and keeps it where unchanged, the edit's own array and object costing as much; a note's
  state as its own map over the
  timeline's, merged when read (no array a note, and the notes sharing the timeline's, but every read two searches
  and an aggregation, and `RealizedNote.State` read as one map everywhere); every read of a render cached by kind
  (rendering's reads are mostly misses, which a search answers cheaply).
  Then, keeping the fingerprint, if a profile still asks for it:
  1. **A state map made compact** (its stake less than reckoned here: a map's states are shared references, which a
     slot of a value would cost as much as, the states come to `FromStates` made by their callers, and a merge's cost
     is its aggregation, which a compact map does too; the notes' memory about what sharing equal states gives): a map's values in slots by kind, unboxed for the 114 kinds of an `int` or a
     `double`, objects for the 28 generic ones, arrays and layers; a `State` made only when asked for, and the
     contributions an explaining trace records kept as now. The building's and the timelines' 48 s and 16 GB its
     stake, the notes' 1.80 MB toward their 0.29 without states; the representation is `StateMap`'s alone (`.States`
     read in five places, `FromStates` in 65), so its callers stay. Measured on a branch of the map before the rest.
  Weighed and left: equal states and maps made one object in a corpus song (measured: the notes 1.80 MB to 0.72, but
  memory alone, the making as slow, and moot once the map is compact); the states no stage or test reads after the
  notes dropped (every kind audited, and a note's state is the song's record of what decided it); states shared as
  they are made, in a table of every song's (a hash on the hottest path and a table that grows); values kept narrower,
  a float for a double or a byte or a short for an int (some 0.1 MB a song each, reckoned from the states' counts:
  a float changes every song and is no quicker, and a narrow int wants every kind's range declared and checked, where
  the compact map's own slots of ints and of doubles keep an int in 4 bytes already).
- **A report of thousands of songs** would make, measure and let go of its seeds past the shared corpus rather than
  cache them; a corpus song keeps about 3 MB, every note's state the most of it, and its making allocates 47 MB
  more for a moment.
- **Tests the review of 16 October 2026 left** (P4): a dyadic pattern's variation over a cycle of another shape, 3+3+2
  or 7/8, repeating no draw made for another place (#237); the improvisation measured on the same songs with it forced
  off, not against the songs that drew none (#276); a part switched to another instrument sitting in its octaves,
  after `RegisterReportTest` says whether any falls outside (#281); the mix filter's opening read as `MixFilter` reads
  it, beyond Trance's four-bar phrases and intros of entries (#289); the scale rule walking its timelines in step, not
  quadratically (#297); a silent start recognised by its trace, its holder exempt alone (#304); the harmony's N.C.
  wherever no pitched part sounds mid-song, and a named chord's root the chords part's (#318).

### Decisions after the notes

`CLAUDE.md` asks a decision be made as state before the notes unless it needs what only the realized notes have. Of
the nine stages after the notes that drew (25 October 2026), the mix filter now runs before them, and pushes, surf
drops, hat rolls, ghosts, the snare's rudiments and the lines' ornaments draw their choices as the song's decisions
(`SongDecisions`), the stages playing them; stop time was already so, its carriers and hits read from the notes. The
audit counted the draws a stage makes in its own file, and missed two given theirs by `SongStages` (26 October): the
instruments a part switches to by section (`InstrumentsOverTime`), now planned before the notes, an instrument switched
to its track's state with the part's octaves on it, which the notes are realized within (a switched instrument's notes
outside its range 1.7%, from 3.4%); and the expression (`Expression`), its song's, its parts' and their sections'
choices now chosen before the notes (`Expression.Plan`, `ExpressionPlan`), the play-out drawing only each note's own
by its place. Left: the twin drawing its instruments and its expression as its riff (`DrawsAs`), which the doubling's
copy could take over only by giving a doubled bass or harmony its source's bends and vibrato, a change to hear rather
than a refactor. Left besides: Drum marks, which chooses its marking drums among those that play by
their notes and marks at their typical loudness, to move once which drums play is a decision of its own. A soloist's
track made from the melody's state (`Solos`) is what it plays as, the melody's line it takes over; the parts' choices
are made after it (`Articulations.Choose`), so that none of the melody's reaches it.

### A tremolo through the song

Built on 25 October 2026: an appearance tremolo-picks its riff's, its rhythm part's or its melody's notes by a chance, a
genre's, and at a step of its speed, both leaning by the appearance's energy as far as its section's rhythm follows it
(`Articulations.TremoloLean`), any note two strokes long or more, so that a line heard quietly comes back picked, and
faster (Black metal's lines plain and later picked in 48 of 64 songs, from 4). Asked as `blackmetal-tremolo`, a song
heard from its plain hearing's last phrase, the return within 16 bars (`Contrast`). A doubled note plays as its source
chose there (`Doubled` naming the part it doubles), the twin as its riff, a harmony as the melody, the bass with the riff,
which holds where the riff picks, as an instrument that cannot pick does. A genre's tremolo may carry a picked line
through its rests (`articulation.tremoloThrough`, Black metal's 100): its notes held each to the next within the phrase
(`PartArticulation.Holds`), stopping at a change of chord, the next note struck there, so that the wall runs on (Black
metal's riff silent 1% of a picking appearance's phrases, from 6%, its rhythm part 2% from 13%); Surf's too since 12
December 2026, the owner hearing its fast picking interrupted, its rests inside a picked run 14.1 a minute to 0.4
(`TremoloBreaksReportTest`; its notes too short to pick, 28 a minute, as Black metal's 23, left as they are), asked as
`surf-tremolo-through`, kept on the owner's word (12 December 2026). A part builds into a
louder appearance now and then (`articulation.tremoloBuild`, Post-rock's 30-50-60, Surf's and Black metal's 10-20-30): its
last bar held through and picked faster each quarter of it, an 8th to the song's finest under the hand's cap (Post-rock's
strokes 3.5, 6.9, 9.7 and 12.8 a second by quarter), heard 8 to 2 (`postrock-build`). Left, in the order to build:

1. **A swell under a picked chord**, the strokes of a held power chord growing louder, Black metal's; a velocity curve
   at the play-out, minor.
2. **A genre's own following**, should listening find Surf's lead picking too seldom in its quieter verses: how far a
   genre's tremolo follows the energy as a genre's shift rather than one lean for all; and the appearances ranked by
   their energy within the song should a song of sections alike in energy pick none apart.

Post-rock, asked for by the owner, built on 26 October 2026 as data of the devices there are (`postRock`): long, its
songs building from near silence (their thirds' loudness 0.04, 0.30, 0.46, 62 of 64 loudest after their start), clean
guitars ringing and arpeggiated, driven where a louder section turns heavy, the tremolo following the energy and
carried through its rests in half the songs, a delay and a hall, ringing out or fading; asked as `postrock-tremolo` and
`postrock-heavy`. A section drawn heavy is heavy only in its appearances louder than the song (30 October 2026), so
that a section heard clean comes back heavy (`GeneratedSection.Appear`): of 266 Post-rock sections drawn heavy, 42 clean
and later heavy, 119 heavy every time and 105 never louder than the song, the guitars driven in 44% of the quieter half's
notes against 52% of the louder's, from 45%; to be asked. A calm section is still its every appearance's, as it makes
its notes otherwise (its drums in half time, its guitars resting), taken up should a calm section be heard to want its
loud return.

## Genres

A genre is the page's data (`Genre`, `GenreChoices`, `Client/genres.json`), every option three amounts, at the plain
end, the middle and the wild end; what each choice does is in the code and the numbers of each in its commit. What is
left:

- **Any genre** (P3, a plan in steps): a song asked for with no genre drawing a preset, or the songs' own as one of its
  outcomes, evenly, so that the plain band stays among them. Done: the presets the server's (`GenrePresetFile`, built
  in), the tests' and the CLI's (`--genre <id>`, 11 October 2026); the page's Any genre draws a preset other than the
  song's, and every event carries the genre, which the dashboard rates by. Put off (11 October 2026): the server
  drawing it from the seed, the page asking for any, as a draw by the seed cannot keep the page's rule of another
  preset than the last, and a link already names the preset drawn; taken up should the API or the CLI want any. Left:
  the default (the songs' own, as now, or any genre) decided by the ratings by genre once a version has enough, and
  not before the retuned presets, Pop and Metal most, are heard. Not weighed by the presets nor leaned by
  conventionality: each preset spans the plainest songs to the wildest.
- **Rock and metal as their bands play them** (P3, from 8 October 2026): what each lacks against the sound of a riff-driven
  hard rock band, a blues-rock band's shuffle, a twin-guitar heavy metal band, thrash and groove metal
  (`RockAndMetalReportTest`). Their solos (73% and 78% of songs) and their riffs of two and four bars (AAAB and ABAB a
  third of their sections) were there already; the organ's solo, Rock's shuffle at its plain end and Metal's clean
  quiet sections are presets now. Left:
  - The riff between the sections (P3): one part alone is a texture already (`TextureKind.Alone`), the riff a genre's
    weight of it, placed as an interlude of its own as a riff section (*The riff's uses*, built 21 October 2026).
  - A melody sung rather than played (P3, `pop-sung-lines` heard and kept 4-0): no singer in General MIDI, so the melody
    stands for a voice by how it phrases, not by its sound. Measured (`SungMelodyReportTest`, 128 songs): its moves
    already sing (repeated 28%, steps 33%, thirds 19%, over a sixth 3%, legato 96%); every phrase of a pattern ends in a
    rest, and a sung section's at half its phrase too (`GenreChoices.Sung`, `PhraseRestTest`), a run outlasting two bars
    18% of the time; its rhythm does not: 20% of bars carry eight notes or more, 29% of its onsets a 16th or less apart,
    68% of phrases start on a downbeat. Done (14 October 2026), step 3: a sung section's melody no finer than 8ths
    (`sung.eighths`, the songs' 100-50-0, the plain sung genres' 100-80-60, Pop's, Soul's and Funk's 80-50-30,
    Hip-hop's, Trap's and the instrumental leads' 20-10-0, by the calm sections' cap, `CompositionStateKinds.ShortestNote`),
    a 16th or less between onsets 29% → 14% the songs', Pop's 30% → 17%, Folk's 25% → 7%, Blues' 22% → 8%, Hip-hop's
    14% kept; asked: `pop-eighths`.
    Cut on review: the busyness leaned down (the cap does it, eight notes a bar at most), the repeat chance up (28%
    already), a phrase starting after the downbeat (73% of Pop's start on it, against no measure of a sung line; by
    listening, should the cap's lines sound square). Not: lyrics or syllables, melisma,
    a singer's vibrato or scoops by pitch bend, Voice Oohs as a lead by default (a pad's slow attack; a weight only by
    listening). A genre's instrumental lines (Techno's and IDM's leads, a riff) keep the choice low, so it is a lean,
    never a rule over every melody.
- **Black metal and IDM, the rest** (October 2026, `NewGenresReportTest`): Black metal tremolo-picks 51% of its
  sections, blasts 20%, double-kicks 20%; IDM, warm and swung at its plainest, an acid line, odd meters (47% of its
  wildest songs), polymeters and rolls at its wildest, breaks 24% of its sections. Left:
  - Rolls splintering into 32nds, a breakbeat chopped and drilled, figures finer than a 16th (P3, by listening): the
    figures' grid in 32nds, should IDM's wildest want more than its hi-hat rolls and fills give.
  - Field recordings, a prepared piano, glitch edits (*Parked*, beyond General MIDI).
- **The hook and the phrase scheme as one** (P3): a hooked section a scheme sung literally, should a trial keep the
  report's repeats (50% of a hooked section's notes at their first bar's places); otherwise kept apart, with the reason.
- **The choices grouped into families** (P4): bass, harmony, form, drum devices, one choice of several chances rather
  than fifteen of one, which would read better in the editor; should the editor grow hard to use.
- **What the genres cannot play yet** (P3, each by what listening to the presets says; `GenreDevicesReportTest`,
  `GenreIdiomsReportTest` the measures):
  - The loop's figures shared, the bass's and the riff's, beside its harmony (`GenreChoices.Loop`).
  - A riser as a lift cue, into a louder section where the band plays on, the riser's own channel there now
    (`Risers`), should a lift want one.
  - The pump on the kick wherever it falls, should a pumping genre's kick leave the beat; it ducks on the beat now.
  - The pinned drums (`GenreChoices.Pins`) in the bars a drop or an entry clears, and the wilder songs that leave a
    role free.
  - The montuno's own rhythm, a two-bar figure anticipating the chord, should the part's syncopated rhythm under
    `ArpeggioPattern.Montuno` (root on the beats, the others off them, Latin's, heard and kept as *montuno*) sound loose.
  - More figures (P3, by listening): a figure for the hi-hat or the snare, a figure of more than
    two bars; the double kick following the riff's accents alone, should every 16th sound a machine.
  - A hook of one or two bars sung through a whole section, its phrase ends let go of; a hooked melody's bars repeat
    about half at most now, a phrase's last bar ending on its held note.
  - A fill's drums leaning to the toms by genre, which the drum groups' state draws, not a genre's choice.
  - A melody's leaping by genre, a lean of its register's freedom and its leap's size: leaning its stepwiseness moved
    the mean move by a tenth of a semitone and the leaps not at all, a melody's leaps coming of a phrase starting
    afresh in another register, its echoes and its landings.
  - A part resting by the section's role (a dub's breakdown), with *A genre's sections differing*.
  - A genre's lean of the phrases' place rules, should it press them, and the songs' own sections of eight bars now
    and then.
  - Articulations played by a plugin's output as a keyswitch or a controller, the one place in `Render` the seam, once
    an output differs from General MIDI.
  - Beyond General MIDI, parked: the gated reverb (one reverb send for the whole drum channel, no gate); an acid
    line's slides and accents past the filter's squelch (`StrongEffect.Squelch`), which has no 303.
- **The rhythm's values against the part's own:** a value moves a setting by steps from where the part rests, so that
  one part's "faster" is another's "as fast as can be"; a value set outright, where it lands, would read the same for
  every part, should listening ask for it.
- **A link replacing the settings kept** (a decision): opening a shared song makes its settings this browser's own,
  so that the next song goes on in them; keeping one's own and offering a way back to them is the other way, should
  listening to shared songs ask for it.
- **Instruments by listening:** asked in the twenty-third round but the dark genres' church organ pads beyond Dark
  jazz's (Black metal's too faint under its guitars) and Chiptune's other parts; General MIDI's triangle missing (its
  bass a bass-and-lead or a square).

## Parked

Ideas with a reason, not planned: none has shown a need. Taken up only when listening or another item asks for one.

- **The twin lead's share and busyness:** a twin leading half a twin song's sections (`doubling.twin` 50), its riff
  barely busier than elsewhere (7.1 notes a bar to 6.7, `LineDoubling.TwinLeadFullness` 0.3); heard good as it is (13
  October 2026), tuned only if listening asks.
- **Segments in any pattern:** bars that mix feels, such as three straight beats and a quintuplet beat; a fill's speed
  change, a rank more for one half of its span, would be a case of it.
- **A drum's sounds together:** a drum is one track, whose note plays one sound, so a run never plays two toms
  together; notes of several sounds on one track would allow it.
- **Patterns by measured features** (syncopation, evenness) as a family, should a target prove out of reach of the
  dyadic engine; euclidean patterns that fit no cycle; a library of idioms such as clave and bossa, which genres may
  take up; and drums generated together, the snare avoiding the kick and the hi-hat filling the gaps.
- **An endless song:** sections generated afresh as it plays, with no ending. The sections generated per appearance
  are a step towards it; the form's plan, its intro and ending, and the song's single pass are not. The time is no
  obstacle: an hour's song asked of the generator is made in one to two seconds, but plays 33 to 45 minutes at 120
  bpm, its form's parts running out (`SongLength`'s free form of up to 32), and the page's length stops at fifteen
  minutes (`LengthScale`); an hour and more is the endless song's, not the length's.
- **A tag** (put off twice, 8 and 10 October 2026): half a pattern before a section changes, which breaks the pattern's grid for the fills' lines and
  the phrases; with the meter as state, an engine's change for a rare idiom.
- **A parallel CLI batch** (P4): `--count` making its songs in parallel; a song takes about a second.
- **The rare devices pruned** (P4, the review of October 2026): a device that plays in under about 1% of songs, with
  and without genres, and was never heard as good, taken out or folded into another, the options at
  `ByConvention(0, 0, 0)` that genres alone reach first; should the stages grow too many to keep.
- **The wild end's one device** (P4, the review of October 2026): a wild song stacks key and tempo changes,
  polymeters, every gentle effect and a strong one; one or two devices a song as its signature, leaned by its facets,
  should the ratings fall at the wild end (the ratings by conventionality).

## Decided, and kept

- **The song's settings in two panels, the mixer within Parts** (decided by the owner 2 November 2026): Composition, the
  song's values, and Parts, whether each part plays and its instrument, the drums' pieces, the song volume and the mix,
  each its own panel with its own count of what is given; the mixer kept in the parts' table rather than a panel of its
  own, a part's row holding what it plays and how it is heard together, its faders given with the part as before.
- **Djent's riffs no stepwiseness of their own** (decided 27 October 2026): Djent's riffs move as Metal's do but go back
  to their pedal from off it 35% of the time against 12% (`RiffIntervalsReportTest`), and off it both ways, by chromatic
  semitones and tones and by dissonant leaps past the octave; a stepwiseness leans one way and answers half of it, and
  the riff's chromatic scale (`riffScale`) already leans the steps, so no preset takes a value of it.
- **No solo in the plainest songs** (decided by the owner 18 October 2026): Rock's and Metal's plainest songs play no
  guitar solo, as the curve rule has it, a solo an unconventional thing that never happens at 0.
- **Analytics written off the request** (decided 11 October 2026): an event is written in 0.042 ms
  (`EventStoreTest.Report_AnEventsWrite`), so a burst of ten thousand holds the lock under half a second; a queue's
  writer would answer no sooner that anyone could tell. The admin password's pause is built (`AdminArea.WrongPasswordPause`).
- **A heavy band's time and backbeat** (decided 11 October 2026): every section keeps time and a kit's bars sound both
  98.5% of the corpus's, Black metal's 98.8% (`KitRolesTest`); the snare under driven guitars is 8 to 11 dB down in a
  render's mids, the sound set's, not the MIDI's, so nothing in the song changes for it.
- **A mix written by the page** (decided 11 October 2026): a change of the mix asks the server for the file again for
  the download alone; writing MIDI in JavaScript to save that request would keep two writers of one format.
- **The diminished scale and tremolo picking as their own items** (decided 11 October 2026): the first is a scale of
  eight notes, against *Harmony in seven steps*; the second is Black metal's figure already, 51% of its sections.
- **Harmony in seven steps, lines in any scale** (decided 9 October 2026, after a trial on 8 October and two reviews):
  scales of other sizes as the harmony's, a section's chords built and moved in a pentatonic, whole-tone or octatonic
  scale, will not be built. The genres play as the code does: harmony from a seven-note scale, melodies gapping it,
  rock's, blues', soul's and metal's pentatonic and blues lines over it, jazz's melodic minor, whole-tone and
  diminished lines over chords moving by its degrees; the lines take any scale already (`LineScales`, the pentatonic
  68% of the plain end's lines). Harmony from another scale is another language, not this one with fewer notes: a
  pentatonic's chords are sus and quartal with no dominant, which the shapes play (Quartal triad, Quartal stack,
  So What, Sus2, Sus4); a whole-tone scale's are all augmented, every move alike, a passage's colour rather than a
  section's harmony; an octatonic's are diminished and 7♭9 moving in minor thirds, shapes and planing's moves both.
  And the seven steps are not arithmetic to generalise but the devices themselves: the root motions (down a fifth,
  ii–V), the degrees genres lean to (♭VII, ♭VI), the cadence's raised seventh, applied dominants, borrowed chords and
  the doublings' thirds and sixths mean something only in a scale with a fifth, a seventh and a parallel mode, so that
  counting them in semitones would leave most without a meaning in a pentatonic (from E in C's, a fifth up is not in
  it) and the code with a branch for every scale that is not seven, for harmony no preset plays; the trial failed at
  once at the cadence (`Progressions.GetCadenceWeights`). What it was wanted for is built or planned: the line scales,
  the shapes, planing, a chord's own scale, and roots off the scale (a planed section's own modes, *Roots off the scale, the rest*). Taken up only for a genre
  whose harmony itself is gapped, an East Asian pop or a modal pentatonic folk, as that genre's own progressions beside
  these rather than these resized.

- **Black metal ends both ways** (heard 8 October 2026, 2 better, 3 worse, 1 not told apart): a raw band's modal ending,
  ♭II, ♭VI or ♭VII into i, the most often, and a symphonic band's classical V–i now and then, its last chord V 22%, its
  leading tone raised 5% (`cadenceDegree`, `cadenceRaise`); the songs' chances of the raise and the chord into home as
  they were.
- **Long cycles, decided against** (10 October 2026, after two trials on 9 October): a part's drawn rhythm runs one
  cycle over a pair of bars or more, its second bar going on from its first; a bar whose period is longer plays the
  first half of a two-bar cycle (`Meter.GetCycles`), starting within it so that it holds the cycle's first beat (16
  December 2026: a phase past the bar had left a tenth of such bars their weaker beats alone, or none), a sparser bar, which the counter-melody's bar patterns draw 70% of
  the time, the bass's 33% (`TwoBarCyclesTest.ReportSlowPatterns`). Played whole over a pair, it changed 230 of 256
  songs and left the second bars empty, its half a rank weaker (the counter-melody's 17% fewer, the bass's 10%,
  `TwoBarCyclesTest.ReportBarsByPlace`); with its notes held across the cycle, the lines' holes closed but the chords',
  the rhythm part's and the counter-melody's stayed, and every slow part grew sparser, the parts' densities tuned
  against a bar of the cycle. The bar is the engine's unit, of the scheme's letters, the state's layers, the melody's
  question and answer, the drums' presence, the fills' lines and the feels; and what two bars of a part give, a second
  bar that answers the first, the schemes (AABA, ABAB), the varied repeat (A′), the question and answer, the phrases of
  three and of four and two, two-bar figures (the claves) and chords of two bars give already. A cycle across the bar
  would cost the engine's unit and a retuning of every slow part for a refinement no listening has missed. A kick
  answered in its second bar or a crash every two bars, should listening miss one, is a figure's data or an edit after
  assembly, as the lift's cues are.
- **Targets from outside, decided against** (10 October 2026): measures of a corpus of real MIDI songs to tune towards
  (the notes a bar by role, the intervals, the syncopation, the chord changes a bar); the songs are tuned by listening
  and the ratings alone.
- **Decided against** (8 October 2026, the review of P3 and P4), each for little heard at its cost or a sound General
  MIDI has not: the drums one by one (GS drum parameters), a flanger, the percussive family's other sounds, sound effects,
  sound design beyond General MIDI, ping-pong echo, modulation (no soundfont maps it), a sustain pedal (notes are held to
  the next already), long fall-offs, the vibraslap's pickup and the drum groups' pulses fading by their sounds; the hook
  at the end (the last section is the chorus most often), a head with solos (AABA and a genre's solos come near it), a
  genre's sections differing (the dynamics' contrast and the phrases' AAB give most of it), the tempo leaning by the
  energy, a key change's common tone and the fills' loudness as layers; and as refactors with no sound, note keys read
  plainly, the drummer as one player or as state, a stage report of notes moved and the notes' memory.
- **The brightness's range** (measured October 2026, spessasynth rendering one note of each family in both soundfonts
  served): closing the brightness (CC74) below the middle darkens every family, the distorted guitar too, to half its
  brightness or less by 48 for a few dB; below 40 most lose 10 to 40 dB, the pads first, so a filter's floor is 40.
  Above the middle only the synths brighten (two to ten times), the acoustic instruments open already, so a tone
  darkens from the sound's own and brightens back to it, never past it but on a synth. The resonance (CC71) adds up to
  8 dB at 84.
- **The tables** that are how often musicians do a thing (the fills' spans and treatments, the landings, the intros
  and endings, the progressions' homes and root motions, the cadences, the scales, the bass's approaches and arrivals,
  the drums' weights, the phrase ends) are convention the draws are pulled towards, and stay tables.
- **The drums' articulation offset stays a list:** every layer's fraction of a drum's sounds is rounded to whole
  sounds and added, so that a layer moves every note under it alike, which an additive number rounded once would not.
- **The scale and a chord's shape are single values that are lists,** set by one layer each (`SingleValuedListsTest`);
  a kind of their own would add a mechanism for a mistake not made, and forbid a section's scale overriding a song's.
- **The chords and the bass are not placed at generation** as the melody is: they already repeat their pitch classes
  where a section plays again, and `Realizer` only chooses their register.
- **The kit's leads among themselves,** the snare and the hi-hat, keep their own feels over the drums' shared layers;
  only the drums that do not lead follow a lead's (`FeelLeads`).
- **A drum keeping time plays grouped cycles (a tresillo) unleaned,** as the other drums do: its convention is a
  genre's to say (see *Genres*).
- **A polymeter's cells are not accented by themselves:** a cell's first note is the motif's, on the frame's downbeat,
  and carries its accent already (0.52 of velocity against the rest's 0.15).
- **The state is realized per map:** of the songs' own time a quarter is realizing notes, each map's state timeline
  built once (`StateTimelineMap`), which is how the state is designed rather than a hot spot to fix.
- **An applied dominant keeps the shape drawn for it,** which its Mixolydian makes a major triad, a dominant seventh
  or a suspended dominant; forcing a seventh would override the shape's draw for the stranger shapes alone.
- **Groove hold stays beside pins** (measured October 2026): a pin decides a part's figure, groove hold leans every
  part steadier, which the principles ask for over pinning more. With it taken out of every preset the pinned measures
  moved 2 points or less, but the unpinned backbeat fell: House's snare on 2 and 4 0.67 -> 0.45, Techno's 0.61 -> 0.47,
  Funk's 0.77 -> 0.68, Blues' 0.71 -> 0.63, where a snare pinned 70% of the time is held by it the rest.
- **Seeds are not stable across versions;** the version labels what was heard (see *Listening data*).
- **Decided in the review of October 2026, not built:** a genre's one rule, which it keeps already, its amounts in
  place of the songs' but a choice drawn in roles, written down on `ByConvention`; a genre resolved once, which the
  request does already (`GenerateSongRequest` checks every choice and option); streams by name (they would move every seed and so lose the
  fingerprint as a refactor's check, for one line saved a stream); a stage's module taking the song's decisions whole
  (it moves the unpacking from `SongStages` into the module, and a module's parameters say what it reads); a stage
  declaring what it reads and writes (`SongDraft`'s fields say who makes them, and CLAUDE.md the two phases). A new
  stage takes `(SongDecisions, SongDraft)`, as fifteen do.
- **No machine learning** (decided 16 October 2026, the owner): no model trained on data and no corpus of other music;
  the generator is rules a person can follow, leaned by data, and another model is proposed as rules.
