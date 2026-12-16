// a part's mute, a speaker struck through, and its solo, headphones
const MUTE_ICON = "M16.5 12A4.5 4.5 0 0 0 14 7.97v2.21l2.45 2.45c.03-.2.05-.41.05-.63zM19 12c0 .94-.2 1.82-.54 2.64l1.51 1.51A8.8 8.8 0 0 0 21 12c0-4.28-2.99-7.86-7-8.77v2.06c2.89.86 5 3.54 5 6.71zM4.27 3 3 4.27 7.73 9H3v6h4l5 5v-6.73l4.25 4.25c-.67.52-1.42.93-2.25 1.18v2.06a8.99 8.99 0 0 0 3.69-1.81L19.73 21 21 19.73l-9-9L4.27 3zM12 4 9.91 6.09 12 8.18V4z";
const SOLO_ICON = "M12 3a9 9 0 0 0-9 9v7a2 2 0 0 0 2 2h3v-8H5v-1a7 7 0 0 1 14 0v1h-3v8h3a2 2 0 0 0 2-2v-7a9 9 0 0 0-9-9z";

/**
 *     A part's or a drum group's mute ("mute") or solo ("solo") as an icon pressed in, which only this page hears: the mixer's
 *     and a phone's parts list's alike, by the name of what it silences, pressed or not, and what a press does.
 */
export function listenButton(kind, name, isPressed, onPress) {
    const label = kind === "mute" ? "Mute" : "Solo";
    const toggle = document.createElement("button");
    toggle.type = "button";
    toggle.className = "icon listen";
    toggle.setAttribute("aria-pressed", String(isPressed));
    toggle.setAttribute("aria-label", `${label} the ${name.toLowerCase()}`);
    toggle.title = `${label} the ${name.toLowerCase()}, here only`;
    toggle.innerHTML = `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${kind === "mute" ? MUTE_ICON : SOLO_ICON}" /></svg>`;
    toggle.addEventListener("click", onPress);
    return toggle;
}
