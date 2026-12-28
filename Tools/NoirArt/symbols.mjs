// Noir Riviera reel symbols, drawn in a 100 x 100 box. Keys are the machine's symbol ids, which never change.

const heartPath = 'M50 86 C32 71 12 57 14 37 C16 19 40 15 50 32 C60 15 84 19 86 37 C88 57 68 71 50 86 Z';
const spadePath = 'M50 11 C65 33 88 44 84 63 C81 77 63 78 54 67 C56 78 61 84 68 89 H32 C39 84 44 78 46 67 C37 78 19 77 16 63 C12 44 35 33 50 11 Z';
const diamondPath = 'M50 8 C58 24 70 38 83 50 C70 62 58 76 50 92 C42 76 30 62 17 50 C30 38 42 24 50 8 Z';

function enamel(path, fill)
{
    return `
        <g filter="url(#lift)">
            <path d="${path}" fill="url(#rose)" stroke="url(#rose)" stroke-width="9" stroke-linejoin="round" filter="url(#relief)"/>
            <path d="${path}" fill="url(#${fill})" stroke="#1a0a06" stroke-opacity="0.55" stroke-width="1"/>
        </g>`;
}

function gloss(centreX, centreY, radiusX, radiusY, angle, opacity)
{
    return `<ellipse cx="${centreX}" cy="${centreY}" rx="${radiusX}" ry="${radiusY}" fill="url(#gloss)" opacity="${opacity}" transform="rotate(${angle} ${centreX} ${centreY})"/>`;
}

function club()
{
    const lobes = [[50, 31], [31, 58], [69, 58]];
    const stem = 'M46 56 C46 74 42 82 34 89 H66 C58 82 54 74 54 56 Z';
    const rim = lobes.map(([x, y]) => `<circle cx="${x}" cy="${y}" r="21.5"/>`).join('');
    const inside = lobes.map(([x, y]) => `<circle cx="${x}" cy="${y}" r="17"/>`).join('');
    return `
        <g filter="url(#lift)">
            <g fill="url(#rose)" stroke="url(#rose)" filter="url(#relief)">${rim}<path d="${stem}" stroke-width="8" stroke-linejoin="round"/></g>
            <g fill="url(#inkFlat)">${inside}<path d="${stem}"/><rect x="42" y="42" width="16" height="18"/></g>
        </g>
        ${gloss(44, 24, 6, 9, 35, 0.6)}${gloss(25, 51, 5, 8, 35, 0.45)}${gloss(63, 51, 5, 8, 35, 0.45)}`;
}

function playingCard(x, y, angle, suitPath, suitFill)
{
    return `
        <g transform="rotate(${angle} ${x + 22} ${y + 62})" filter="url(#lift)">
            <rect x="${x}" y="${y}" width="44" height="62" rx="5" fill="url(#ivory)" stroke="url(#rose)" stroke-width="2.4"/>
            <rect x="${x + 3.4}" y="${y + 3.4}" width="37.2" height="55.2" rx="3" fill="none" stroke="#b7845b" stroke-opacity="0.5" stroke-width="0.6"/>
            <text x="${x + 10.5}" y="${y + 17}" text-anchor="middle" font-family="Playfair" font-weight="800" font-size="16" fill="${suitFill === 'enamelRed' ? '#a30f2a' : '#141a35'}">A</text>
            <g transform="translate(${x + 8} ${y + 22}) scale(0.28)"><path d="${suitPath}" fill="url(#${suitFill})" stroke="url(#rose)" stroke-width="4"/></g>
            <g transform="translate(${x + 7.6} ${y + 18}) scale(0.06)"><path d="${suitPath}" fill="${suitFill === 'enamelRed' ? '#a30f2a' : '#141a35'}"/></g>
        </g>`;
}

function chip()
{
    const notches = [];
    for (let index = 0; index < 8; index++)
    {
        notches.push(`<path d="M44.5 7.5 A43 43 0 0 1 55.5 7.5 L53.8 20.5 A30 30 0 0 0 46.2 20.5 Z" fill="url(#ivory)" stroke="#6b4127" stroke-width="0.6" transform="rotate(${index * 45} 50 50)"/>`);
    }
    const beads = [];
    for (let index = 0; index < 24; index++)
    {
        beads.push(`<circle cx="50" cy="23.6" r="0.9" fill="#f6e0c6" transform="rotate(${index * 15} 50 50)"/>`);
    }
    return `
        <g filter="url(#lift)">
            <circle cx="50" cy="50" r="44" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="41.5" fill="url(#wine)"/>
            ${notches.join('')}
            <circle cx="50" cy="50" r="29" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="27.2" fill="#2a0912"/>
            ${beads.join('')}
            <circle cx="50" cy="50" r="23.6" fill="url(#rose)"/>
            <circle cx="50" cy="50" r="22" fill="url(#enamelRed)"/>
            <text x="49.5" y="58.5" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="800" font-size="24" fill="url(#rose)" stroke="#3a0610" stroke-width="0.7" paint-order="stroke">1K</text>
        </g>
        <path d="M14 38 A38 38 0 0 1 60 13 A46 46 0 0 0 14 38 Z" fill="#fff" opacity="0.28"/>`;
}

function coupe()
{
    const bubbles = [[36, 34, 1.7], [44, 40, 1.2], [52, 33, 1.5], [60, 39, 1.9], [66, 32, 1.2], [48, 45, 1], [41, 30, 1], [57, 45, 1.1], [31, 30, 1.1]];
    const rising = [[47, 16, 1.4], [55, 11, 1], [51, 20.5, 0.9], [60, 17, 1.2], [41, 12, 0.9]];
    const fizz = bubbles.concat(rising).map(([x, y, r]) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff" opacity="0.85"/>`).join('');
    return `
        <g filter="url(#lift)">
            <path d="M12 24 H88 C88 46 69 56 50 56 C31 56 12 46 12 24 Z" fill="url(#glass)"/>
            <path d="M16 28 H84 C82 44 66 52.5 50 52.5 C34 52.5 18 44 16 28 Z" fill="url(#champagne)"/>
            <ellipse cx="50" cy="28" rx="34" ry="4" fill="#fff3bd"/>
            <path d="M12 24 H88 C88 46 69 56 50 56 C31 56 12 46 12 24 Z" fill="none" stroke="#dbe7ff" stroke-opacity="0.65" stroke-width="1.2"/>
            <ellipse cx="50" cy="24" rx="38" ry="4.6" fill="none" stroke="url(#rose)" stroke-width="2.6" filter="url(#relief)"/>
            <path d="M47 55 C49 64 48.6 74 46 82 H54 C51.4 74 51 64 53 55 Z" fill="url(#roseAcross)"/>
            <circle cx="50" cy="60" r="4" fill="url(#rose)" filter="url(#relief)"/>
            <ellipse cx="50" cy="86" rx="24" ry="6" fill="url(#rose)" filter="url(#relief)"/>
            <ellipse cx="50" cy="84.6" rx="18" ry="3.4" fill="#fff0e1" opacity="0.4"/>
        </g>
        ${fizz}
        <path d="M18 30 C20 41 28 47 36 50 C28 44 24 38 23 30 Z" fill="#fff" opacity="0.65"/>`;
}

// A brilliant seen from the side: a table, a crown of facets and a pavilion running to the point
function brilliant()
{
    return `
        <path d="M22 28 L36 10 H64 L78 28 L50 56 Z" fill="url(#stone)" stroke="#5b6f96" stroke-width="0.8"/>
        <path d="M36 10 L43 28 L50 10 Z" fill="#fff" opacity="0.95"/><path d="M50 10 L57 28 L64 10 Z" fill="#bcd2f7"/>
        <path d="M22 28 L36 10 L43 28 Z" fill="#a9c1ea"/><path d="M64 10 L78 28 H57 Z" fill="#eef5ff"/>
        <path d="M43 28 L50 10 L57 28 Z" fill="#d6e5ff"/>
        <path d="M22 28 H43 L50 56 Z" fill="#dfeaff"/><path d="M43 28 H57 L50 56 Z" fill="#8fabd8"/><path d="M57 28 H78 L50 56 Z" fill="#b4caf0"/>
        <path d="M31 28 L50 56 L37 28 Z" fill="#fff" opacity="0.8"/><path d="M63 28 L50 56 L69 28 Z" fill="#6f8dc0" opacity="0.7"/>`;
}

function ring()
{
    return `
        <g filter="url(#lift)">
            <ellipse cx="50" cy="68" rx="25" ry="22.5" fill="none" stroke="url(#rose)" stroke-width="7.5" filter="url(#relief)"/>
            <ellipse cx="50" cy="68" rx="25" ry="22.5" fill="none" stroke="#fff0e1" stroke-opacity="0.55" stroke-width="1" stroke-dasharray="30 120" stroke-dashoffset="-70"/>
            <path d="M34 42 L30 27 M66 42 L70 27 M44 47 L42 27 M56 47 L58 27" stroke="url(#rose)" stroke-width="3.4" stroke-linecap="round"/>
            <path d="M36 42 H64 L56 52 H44 Z" fill="url(#rose)" filter="url(#relief)"/>
            ${brilliant()}
            <path d="M31 31 L29 26 M69 31 L71 26" stroke="#fff0e1" stroke-width="3" stroke-linecap="round"/>
        </g>
        ${sparkle(74, 12, 8)}${sparkle(26, 17, 4.5)}`;
}

function sparkle(x, y, size)
{
    const waist = size * 0.13;
    return `<path d="M${x} ${y - size} L${x + waist} ${y - waist} L${x + size} ${y} L${x + waist} ${y + waist} L${x} ${y + size} L${x - waist} ${y + waist} L${x - size} ${y} L${x - waist} ${y - waist} Z" fill="#fff"/>`;
}

function horseshoe()
{
    const shoe = 'M26 88 C10 64 8 12 50 12 C92 12 90 64 74 88 L60 84 C70 62 72 31 50 31 C28 31 30 62 40 84 Z';
    const nails = [[24.5, 70], [20.5, 54], [23, 37], [34, 24.5], [66, 24.5], [77, 37], [79.5, 54], [75.5, 70]];
    const studs = nails.map(([x, y]) => `<circle cx="${x}" cy="${y}" r="2.9" fill="#3a0610"/><circle cx="${x - 0.5}" cy="${y - 0.6}" r="2" fill="url(#enamelRed)"/>`).join('');
    return `
        <g filter="url(#lift)">
            <path d="${shoe}" fill="url(#rose)" stroke="url(#rose)" stroke-width="5" stroke-linejoin="round" filter="url(#relief)"/>
            <path d="${shoe}" fill="none" stroke="#6b4127" stroke-opacity="0.65" stroke-width="0.9"/>
            ${studs}
            <g transform="translate(35 41) scale(0.3)"><path d="${heartPath}" fill="url(#rose)" stroke="url(#rose)" stroke-width="13"/><path d="${heartPath}" fill="url(#enamelRed)"/></g>
        </g>`;
}

function seven()
{
    const digit = (attributes) => `<text x="50" y="80" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="900" font-size="100" style="font-feature-settings:'lnum'" ${attributes}>7</text>`;
    return `
        <g filter="url(#lift)">
            ${digit('fill="url(#rose)" stroke="url(#rose)" stroke-width="9" stroke-linejoin="round" filter="url(#relief)"')}
            ${digit('fill="url(#enamelRed)" stroke="#40040f" stroke-width="0.8"')}
        </g>
        ${sparkle(77, 20, 8)}${sparkle(24, 31, 4)}`;
}

// A suite key on a velvet tassel: the way into the casino's safe room
function key()
{
    return `
        <g filter="url(#lift)" transform="rotate(38 50 50)">
            <path d="M46 40 H54 V92 H46 Z" fill="url(#roseAcross)"/>
            <path d="M54 72 H70 V78 H64 V81 H70 V88 H54 Z" fill="url(#rose)" filter="url(#relief)"/>
            <rect x="42.5" y="42" width="15" height="5" rx="2.5" fill="url(#rose)" filter="url(#relief)"/>
            <rect x="43.5" y="50" width="13" height="3.4" rx="1.7" fill="url(#rose)"/>
            <path fill-rule="evenodd" d="M50 0 C60 0 63 8 60 13 C68 10 76 15 76 24 C76 34 66 38 60 34 C60 40 55 43 50 43 C45 43 40 40 40 34 C34 38 24 34 24 24 C24 15 32 10 40 13 C37 8 40 0 50 0 Z M50 15 A8.5 8.5 0 1 0 50 32 A8.5 8.5 0 1 0 50 15 Z" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="23.5" r="7.4" fill="url(#rose)"/><circle cx="50" cy="23.5" r="6" fill="url(#enamelRed)"/>
            <ellipse cx="48" cy="21" rx="2" ry="1.4" fill="#fff" opacity="0.7"/>
        </g>`;
}

function monogram()
{
    const beads = [];
    for (let index = 0; index < 40; index++)
    {
        beads.push(`<circle cx="50" cy="9.6" r="0.95" fill="#fff0e1" transform="rotate(${index * 9} 50 50)"/>`);
    }
    return `
        <g filter="url(#lift)">
            <circle cx="50" cy="50" r="46" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="42.4" fill="#0c1024"/>
            ${beads.join('')}
            <circle cx="50" cy="50" r="38" fill="url(#rose)"/>
            <circle cx="50" cy="50" r="36.6" fill="url(#midnight)"/>
            <text x="48.5" y="51" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="900" font-size="38" letter-spacing="-2" fill="url(#rose)" filter="url(#relief)">NR</text>
            <path d="M6 57 H94 L88 66 L94 77 H6 L12 66 Z" fill="url(#rose)" filter="url(#relief)"/>
            <path d="M10.5 59.4 H89.5 L84.6 66 L89.5 74.6 H10.5 L15.4 66 Z" fill="url(#wine)"/>
            <text x="51.6" y="72.6" text-anchor="middle" font-family="Playfair" font-weight="800" font-size="15.5" letter-spacing="3.2" fill="url(#rose)">WILD</text>
        </g>`;
}

function roulette()
{
    const pockets = [];
    const count = 24;
    for (let index = 0; index < count; index++)
    {
        const fill = index === 0 ? '#1d6b4a' : index % 2 === 0 ? '#0e1226' : '#a3122c';
        pockets.push(`<path d="M50 50 L44.96 11.7 A38.6 38.6 0 0 1 55.04 11.7 Z" fill="${fill}" stroke="#e9c9a6" stroke-width="0.7" transform="rotate(${index * 360 / count} 50 50)"/>`);
    }
    const spokes = [];
    for (let index = 0; index < 4; index++)
    {
        spokes.push(`<g transform="rotate(${index * 90 + 45} 50 50)"><path d="M48.4 50 L49 33 H51 L51.6 50 Z" fill="url(#rose)"/><circle cx="50" cy="32" r="2.8" fill="url(#rose)" filter="url(#relief)"/></g>`);
    }
    return `
        <g filter="url(#lift)">
            <circle cx="50" cy="50" r="46.5" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="43" fill="url(#walnut)"/>
            <circle cx="50" cy="50" r="39.6" fill="url(#rose)"/>
            ${pockets.join('')}
            <circle cx="50" cy="50" r="27" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="25" fill="url(#walnut)"/>
            <circle cx="50" cy="50" r="17" fill="none" stroke="#e9c9a6" stroke-opacity="0.5" stroke-width="0.8"/>
            ${spokes.join('')}
            <circle cx="50" cy="50" r="7.5" fill="url(#rose)" filter="url(#relief)"/>
            <circle cx="50" cy="50" r="3.6" fill="url(#enamelRed)"/>
            <circle cx="66.6" cy="21.2" r="4" fill="#fff"/><circle cx="67.4" cy="22.2" r="3" fill="#cdd6ea" opacity="0.7"/>
        </g>
        <path d="M12 38 A40 40 0 0 1 58 10.5 A50 50 0 0 0 12 38 Z" fill="#fff" opacity="0.22"/>`;
}

function tiara()
{
    const stones = [[50, 30, 8.6], [31, 43, 6], [69, 43, 6], [16.5, 55, 4.2], [83.5, 55, 4.2]];
    const drops = stones.map(([x, y, r]) => `
        <circle cx="${x}" cy="${y}" r="${r + 2.2}" fill="url(#rose)" filter="url(#relief)"/>
        <circle cx="${x}" cy="${y}" r="${r}" fill="${x === 50 ? 'url(#enamelRed)' : 'url(#stone)'}"/>
        <path d="M${x - r * 0.6} ${y - r * 0.1} L${x} ${y - r * 0.75} L${x + r * 0.6} ${y - r * 0.1} L${x} ${y + r * 0.75} Z" fill="#fff" opacity="${x === 50 ? 0.28 : 0.6}"/>`).join('');
    const pearls = [];
    for (let index = 0; index < 11; index++)
    {
        const x = 10 + index * 8;
        const y = 78.5 + Math.pow((x - 50) / 40, 2) * -7;
        pearls.push(`<circle cx="${x}" cy="${y}" r="2.9" fill="url(#pearl)"/>`);
    }
    return `
        <g filter="url(#lift)">
            <path d="M8 72 C10 62 13 58 16.5 47 C20 58 25 58 31 32 C36 50 43 48 50 13 C57 48 64 50 69 32 C75 58 80 58 83.5 47 C87 58 90 62 92 72 Q50 88 8 72 Z" fill="url(#rose)" filter="url(#relief)"/>
            <path d="M22 70 C24 62 28 60 31 55 C36 62 43 60 50 44 C57 60 64 62 69 55 C72 60 76 62 78 70 Q50 78 22 70 Z" fill="#1a0a18" opacity="0.78"/>
            <path d="M31 70 Q41 52 50 71 Q59 52 69 70" fill="none" stroke="url(#rose)" stroke-width="2"/>
            <path d="M7 70 Q50 87 93 70 L91 82 Q50 98 9 82 Z" fill="url(#rose)" filter="url(#relief)"/>
            ${pearls.join('')}
            ${drops}
            <circle cx="50" cy="12" r="3.6" fill="url(#pearl)"/><circle cx="31" cy="30.5" r="2.6" fill="url(#pearl)"/><circle cx="69" cy="30.5" r="2.6" fill="url(#pearl)"/>
        </g>
        ${sparkle(58, 21, 6)}${sparkle(26, 38, 4)}`;
}

export const paths = { heart: heartPath, spade: spadePath, diamond: diamondPath };

export const symbols = {
    card_10: club(),
    card_J: enamel(diamondPath, 'enamelRed') + '<path d="M50 14 L24 50 H50 Z" fill="#fff" opacity="0.16"/><path d="M50 14 L24 50 L36 50 Z" fill="#fff" opacity="0.18"/>',
    card_Q: enamel(heartPath, 'enamelRed') + gloss(31, 36, 8, 13, 38, 0.8) + gloss(68, 32, 5, 7, -30, 0.35),
    card_K: enamel(spadePath, 'enamelInk') + gloss(35, 47, 7, 14, 38, 0.6),
    card_A: playingCard(9, 20, -13, spadePath, 'enamelInk') + playingCard(42, 20, 13, heartPath, 'enamelRed'),
    emerald: chip(),
    sapphire: coupe(),
    ruby: ring(),
    ankh: horseshoe(),
    gold_bars: seven(),
    vault_key: key(),
    wild: monogram(),
    vault_seal: roulette(),
    crown: tiara(),
};
