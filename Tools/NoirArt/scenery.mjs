// The room, the velvet booth, the reel frame, the safe and the interface pieces: [folder/name, width, height, svg]
import { paths } from './symbols.mjs';

function argyle(width, height, step, opacity)
{
    const lines = [];
    for (let x = -height; x < width + height; x += step)
    {
        lines.push(`M${x} 0 L${x + height} ${height} M${x} 0 L${x - height} ${height}`);
    }
    return `<path d="${lines.join(' ')}" stroke="#E9C9A6" stroke-opacity="${opacity}" stroke-width="1.5" fill="none"/>`;
}

// A repeatable random source, so rebuilding the art gives the same picture
function seeded(seed)
{
    let state = seed;
    return () =>
    {
        state = (state * 16807) % 2147483647;
        return state / 2147483647;
    };
}

function rounded(width, height, radius, inset, attributes)
{
    return `<rect x="${inset}" y="${inset}" width="${width - inset * 2}" height="${height - inset * 2}" rx="${radius - inset}" ${attributes}/>`;
}

function cityLights(width, horizon, count, seed)
{
    const random = seeded(seed);
    const lights = [];
    for (let index = 0; index < count; index++)
    {
        const x = random() * width;
        const y = horizon - Math.pow(random(), 2.2) * 150;
        const radius = 1.2 + random() * 2.2;
        const colour = random() > 0.25 ? '#FFD9A0' : '#FFF4E0';
        const strength = 0.35 + random() * 0.6;
        lights.push(`<circle cx="${x}" cy="${y}" r="${radius * 4.5}" fill="url(#halo)" opacity="${strength * 0.7}"/><circle cx="${x}" cy="${y}" r="${radius}" fill="${colour}" opacity="${strength}"/>`);
        lights.push(`<rect x="${x - radius * 0.6}" y="${horizon + 4}" width="${radius * 1.2}" height="${20 + random() * 90}" fill="${colour}" opacity="${strength * 0.13}"/>`);
    }
    return lights.join('');
}

// A tall window onto the bay, framed in rose gold with a curtain on its outer side
function bayWindow(x, width, side)
{
    const arch = `M${x} 960 V330 A${width / 2} ${width / 2} 0 0 1 ${x + width} 330 V960 Z`;
    const clip = side < 0 ? 'left' : 'right';
    const folds = [];
    for (let index = 0; index < 6; index++)
    {
        const start = side < 0 ? x - 70 + index * 24 : x + width + 70 - index * 24;
        folds.push(`<path d="M${start} -10 C${start + side * -10} 380 ${start + side * -26} 640 ${start + side * 14} 960" stroke="${index % 2 === 0 ? '#5A1024' : '#1A030A'}" stroke-width="26" fill="none"/>`);
    }
    return `
        <clipPath id="${clip}"><path d="${arch}"/></clipPath>
        <g clip-path="url(#${clip})">
            <rect x="${x}" y="100" width="${width}" height="900" fill="url(#night)"/>
            <circle cx="${side < 0 ? x + width * 0.62 : x + width * 0.3}" cy="262" r="${side < 0 ? 34 : 0}" fill="#FFF4E0"/>
            <circle cx="${x + width * 0.62}" cy="262" r="${side < 0 ? 120 : 0}" fill="url(#halo)" opacity="0.7"/>
            <path d="M${x} 700 C${x + 60} 620 ${x + 110} 660 ${x + 170} 600 C${x + 220} 560 ${x + 260} 640 ${x + width} 590 V760 H${x} Z" fill="#070B1C"/>
            <rect x="${x}" y="742" width="${width}" height="260" fill="url(#sea)"/>
            <g>${cityLights(1920, 742, 330, 4711)}</g>
        </g>
        <path d="${arch}" fill="none" stroke="url(#rose)" stroke-width="7"/>
        <path d="M${x + width / 2} ${330 - width / 2} V960 M${x} 330 H${x + width} M${x} 545 H${x + width}" stroke="#B7845B" stroke-width="3.5" opacity="0.75"/>
        ${folds.join('')}`;
}

function room()
{
    return `
        <defs>
            <radialGradient id="wall" cx="0.5" cy="0.45" r="0.7"><stop offset="0" stop-color="#232C55"/><stop offset="0.55" stop-color="#0E132B"/><stop offset="1" stop-color="#05070F"/></radialGradient>
            <linearGradient id="night" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#060A1E"/><stop offset="0.7" stop-color="#1B2758"/><stop offset="1" stop-color="#3B3560"/></linearGradient>
            <linearGradient id="sea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1A2450"/><stop offset="1" stop-color="#070A18"/></linearGradient>
        </defs>
        <rect width="1920" height="1080" fill="url(#wall)"/>${argyle(1920, 1080, 120, 0.06)}
        ${bayWindow(70, 260, -1)}${bayWindow(1590, 260, 1)}
        <rect y="930" width="1920" height="150" fill="#05070F"/><rect y="926" width="1920" height="4" fill="#B7845B" opacity="0.7"/>`;
}

// The arch behind the reels: buttoned velvet, bulbs along its edge
function booth()
{
    const arch = (inset) => `M${20 + inset} ${890 - inset} V${635} A${615 - inset} ${615 - inset} 0 0 1 ${1250 - inset} 635 V${890 - inset} Z`;
    const buttons = [];
    for (let row = 0; row < 20; row++)
    {
        for (let column = 0; column < 14; column++)
        {
            const x = 40 + column * 95 + (row % 2) * 47.5;
            const y = 2 + row * 47.5;
            buttons.push(`<path d="M${x} ${y} l47.5 47.5 M${x} ${y} l-47.5 47.5" stroke="#14030A" stroke-opacity="0.75" stroke-width="5"/><path d="M${x + 2} ${y + 6} l45 45 M${x - 2} ${y + 6} l-45 45" stroke="#9A2A48" stroke-opacity="0.28" stroke-width="3"/><circle cx="${x}" cy="${y}" r="5.5" fill="#6b1830" stroke="#14030A" stroke-width="2"/>`);
        }
    }
    const bulbs = [];
    for (let angle = 180; angle <= 360; angle += 5)
    {
        const radians = angle * Math.PI / 180;
        const x = 635 + Math.cos(radians) * 599;
        const y = 635 + Math.sin(radians) * 599;
        bulbs.push(`<circle cx="${x}" cy="${y}" r="17" fill="url(#halo)"/><circle cx="${x}" cy="${y}" r="4.6" fill="#FFF0D0"/>`);
    }
    return `
        <defs><radialGradient id="spot" gradientUnits="userSpaceOnUse" cx="635" cy="150" r="620"><stop offset="0" stop-color="#FF9A7A" stop-opacity="0.16"/><stop offset="1" stop-color="#000" stop-opacity="0.38"/></radialGradient><clipPath id="inner"><path d="${arch(28)}"/></clipPath></defs>
        <path d="${arch(-8)}" fill="none" stroke="#E9C9A6" stroke-opacity="0.45" stroke-width="2"/>
        <path d="${arch(0)}" fill="#12071A"/>
        <path d="${arch(2)}" fill="none" stroke="url(#rose)" stroke-width="5"/>
        <path d="${arch(28)}" fill="url(#velvet)"/>
        <g clip-path="url(#inner)">${buttons.join('')}<rect width="1270" height="900" fill="url(#spot)"/></g>
        <path d="${arch(28)}" fill="none" stroke="url(#rose)" stroke-width="3"/>
        ${bulbs.join('')}`;
}

function logo()
{
    return `
        <g filter="url(#lift)">
            <text x="404" y="42" text-anchor="middle" font-family="Cinzel" font-size="25" letter-spacing="13" fill="#E3BE9B">MONTE · CARLO · MCMXXIX</text>
            <text x="400" y="166" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="800" font-size="128" fill="url(#rose)" filter="url(#relief)">Noir Riviera</text>
        </g>`;
}

// 9-sliced round the reel window; its middle is open
function frame()
{
    return `
        <path fill-rule="evenodd" d="M30 0 H482 A30 30 0 0 1 512 30 V482 A30 30 0 0 1 482 512 H30 A30 30 0 0 1 0 482 V30 A30 30 0 0 1 30 0 Z M40 40 V472 H472 V40 Z" fill="#070A17"/>
        <rect x="5" y="5" width="502" height="502" rx="26" fill="none" stroke="url(#rose)" stroke-width="10"/>
        <rect x="16" y="16" width="480" height="480" rx="18" fill="none" stroke="#B7845B" stroke-opacity="0.6" stroke-width="2"/>
        <rect x="38" y="38" width="436" height="436" fill="none" stroke="#E9C9A6" stroke-opacity="0.3" stroke-width="2"/>`;
}

function cell()
{
    return `
        <defs><radialGradient id="cellFill" cx="0.5" cy="0.4" r="0.75"><stop offset="0" stop-color="#26305C"/><stop offset="1" stop-color="#0A0E20"/></radialGradient></defs>
        <rect width="392" height="364" fill="#070A17"/>
        <rect x="9" y="9" width="374" height="346" rx="12" fill="url(#cellFill)" stroke="#5B679A" stroke-opacity="0.3" stroke-width="2"/>`;
}

function windowShadow()
{
    return `<defs><filter id="soft"><feGaussianBlur stdDeviation="7"/></filter></defs>
        <path filter="url(#soft)" fill-rule="evenodd" fill="#000" fill-opacity="0.75" d="M-40 -40 H168 V168 H-40 Z M8 8 V120 H120 V8 Z"/>`;
}

// The spin button's outer ring: a roulette rotor that turns
function rotor()
{
    const pockets = [];
    const count = 36;
    for (let index = 0; index < count; index++)
    {
        const fill = index === 0 ? '#1d6b4a' : index % 2 === 0 ? '#0e1226' : '#A3122C';
        pockets.push(`<path d="M50 50 L46.27 7.35 A42.8 42.8 0 0 1 53.73 7.35 Z" fill="${fill}" stroke="#E9C9A6" stroke-width="0.5" transform="rotate(${index * 10} 50 50)"/>`);
    }
    return `<mask id="hole"><rect width="100" height="100" fill="#fff"/><circle cx="50" cy="50" r="31" fill="#000"/></mask>
        <g mask="url(#hole)">
            <circle cx="50" cy="50" r="49" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="50" r="46.6" fill="url(#walnut)"/>
            <circle cx="50" cy="50" r="43.8" fill="url(#rose)"/>${pockets.join('')}
            <circle cx="50" cy="50" r="33.4" fill="url(#rose)" filter="url(#relief)"/>
        </g>`;
}

function spinFace()
{
    return `
        <defs><radialGradient id="disc" cx="0.5" cy="0.28" r="0.8"><stop offset="0" stop-color="#FFF6EC"/><stop offset="0.4" stop-color="#EBCBA8"/><stop offset="0.85" stop-color="#A06E47"/><stop offset="1" stop-color="#5E3820"/></radialGradient></defs>
        <circle cx="50" cy="50" r="49" fill="#04060F"/><circle cx="50" cy="50" r="46.6" fill="url(#rose)"/>
        <circle cx="50" cy="50" r="44.6" fill="url(#disc)" filter="url(#relief)"/>
        <circle cx="50" cy="50" r="38" fill="none" stroke="#5E3820" stroke-opacity="0.45" stroke-width="0.7"/>
        <ellipse cx="50" cy="24" rx="26" ry="12" fill="#fff" opacity="0.28"/>`;
}

// The safe room's round door: a dial and a five-spoked wheel
function safeDoor()
{
    const bolts = [];
    for (let index = 0; index < 16; index++)
    {
        bolts.push(`<circle cx="50" cy="8.2" r="1.9" fill="url(#rose)" filter="url(#relief)" transform="rotate(${index * 22.5} 50 50)"/>`);
    }
    const ticks = [];
    for (let index = 0; index < 60; index++)
    {
        const length = index % 5 === 0 ? 3.2 : 1.7;
        ticks.push(`<rect x="49.75" y="15.6" width="0.5" height="${length}" fill="#F6E0C6" transform="rotate(${index * 6} 50 50)"/>`);
    }
    const spokes = [];
    for (let index = 0; index < 5; index++)
    {
        spokes.push(`<g transform="rotate(${index * 72} 50 50)"><path d="M48.2 50 L48.9 27 H51.1 L51.8 50 Z" fill="url(#roseAcross)"/><circle cx="50" cy="26" r="3.4" fill="url(#rose)" filter="url(#relief)"/></g>`);
    }
    return `
        <circle cx="50" cy="50" r="49" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="50" r="46.8" fill="url(#midnight)"/>
        <circle cx="50" cy="50" r="46.8" fill="#05070F" opacity="0.35"/>${bolts.join('')}
        <circle cx="50" cy="50" r="37" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="50" r="35.6" fill="url(#wine)"/>${ticks.join('')}
        <circle cx="50" cy="50" r="30" fill="none" stroke="url(#rose)" stroke-width="0.8"/>
        <circle cx="50" cy="50" r="20" fill="none" stroke="url(#rose)" stroke-width="2.4" filter="url(#relief)"/>${spokes.join('')}
        <circle cx="50" cy="50" r="10" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="50" r="7.6" fill="url(#midnight)"/>
        <text x="49.4" y="53.4" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="800" font-size="9.4" fill="url(#rose)">NR</text>`;
}

// A small lacquered safe, one of the twelve on the safe room's shelves
function safe()
{
    return `
        <defs><linearGradient id="steel" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#3A477F"/><stop offset="0.5" stop-color="#18204250"/><stop offset="0.5" stop-color="#182042"/><stop offset="1" stop-color="#0A0E20"/></linearGradient></defs>
        <g filter="url(#lift)">
            <rect x="10" y="98" width="12" height="9" rx="2" fill="url(#rose)"/><rect x="78" y="98" width="12" height="9" rx="2" fill="url(#rose)"/>
            <rect x="4" y="16" width="92" height="84" rx="7" fill="url(#rose)" filter="url(#relief)"/>
            <rect x="6.4" y="18.4" width="87.2" height="79.2" rx="5.4" fill="#0A0E20"/>
            <rect x="11" y="23" width="78" height="70" rx="4" fill="url(#steel)" stroke="#E9C9A6" stroke-opacity="0.8" stroke-width="1"/>
            <rect x="15" y="27" width="70" height="62" rx="2.5" fill="none" stroke="#B7845B" stroke-opacity="0.65" stroke-width="0.7"/>
            <rect x="8" y="33" width="5" height="12" rx="1.5" fill="url(#rose)"/><rect x="8" y="71" width="5" height="12" rx="1.5" fill="url(#rose)"/>
            <circle cx="50" cy="58" r="18.5" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="58" r="15.8" fill="url(#wine)"/>
            ${[0, 60, 120].map(angle => `<rect x="48.8" y="43.5" width="2.4" height="29" rx="1.2" fill="url(#rose)" transform="rotate(${angle} 50 58)"/>`).join('')}
            <circle cx="50" cy="58" r="5.6" fill="url(#rose)" filter="url(#relief)"/>
            <path d="M12 24 H60 L30 92 H12 Z" fill="#fff" opacity="0.06"/>
        </g>`;
}

// The house detective: a fedora over a watching eye, white so the game can tint it
function detective()
{
    return `
        <path d="M14 47 C30 40 34 38 37 18 C40 6 56 12 64 9 C72 6 85 6 88 18 C92 38 100 41 116 45 C128 50 104 58 64 58 C24 58 4 53 14 47 Z" fill="#fff"/>
        <path d="M36 36 C52 42 78 42 92 35 L93 40 C78 47 50 47 35 41 Z" fill="#000" opacity="0.55"/>
        <path fill-rule="evenodd" d="M26 68 Q64 44 102 68 Q64 92 26 68 Z M64 57 A11 11 0 1 0 64 79 A11 11 0 1 0 64 57 Z" fill="#fff"/><circle cx="64" cy="68" r="5" fill="#fff"/>`;
}

// Rows of deposit boxes under a warm lamp, dark enough for the safes in front to stand out
function safeRoom()
{
    const random = seeded(1929);
    const boxes = [];
    for (let row = 0; row < 11; row++)
    {
        for (let column = 0; column < 16; column++)
        {
            const x = column * 120;
            const y = 70 + row * 88;
            const shade = 0.55 + random() * 0.45;
            boxes.push(`<g opacity="${shade}"><rect x="${x + 4}" y="${y + 4}" width="112" height="80" rx="4" fill="#2A3463" stroke="#B7845B" stroke-width="2"/><rect x="${x + 12}" y="${y + 12}" width="96" height="64" rx="2" fill="none" stroke="#E9C9A6" stroke-opacity="0.25" stroke-width="1.5"/><circle cx="${x + 60}" cy="${y + 50}" r="7" fill="url(#rose)"/><rect x="${x + 58.6}" y="${y + 47}" width="2.8" height="7" fill="#1a0a06"/><rect x="${x + 42}" y="${y + 22}" width="36" height="11" rx="2" fill="#E9C9A6" opacity="0.6"/></g>`);
        }
    }
    return `
        <defs><radialGradient id="lamp" gradientUnits="userSpaceOnUse" cx="960" cy="430" r="1150"><stop offset="0" stop-color="#2A1A20" stop-opacity="0.62"/><stop offset="0.45" stop-color="#080A18" stop-opacity="0.76"/><stop offset="1" stop-color="#020308" stop-opacity="0.94"/></radialGradient>
        <linearGradient id="ceiling" x1="0" y1="0" x2="0" y2="1"><stop offset="0.45" stop-color="#04060F" stop-opacity="0.94"/><stop offset="1" stop-color="#04060F" stop-opacity="0"/></linearGradient>
        <linearGradient id="floor" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#4A0D1C"/><stop offset="1" stop-color="#12030A"/></linearGradient></defs>
        <rect width="1920" height="1280" fill="#0B1024"/>${boxes.join('')}
        <rect width="1920" height="1280" fill="url(#lamp)"/><rect width="1920" height="380" fill="url(#ceiling)"/>
        <rect y="984" width="1920" height="296" fill="url(#floor)"/><rect y="980" width="1920" height="5" fill="url(#rose)"/>`;
}

function cardBack()
{
    const lattice = [];
    for (let offset = -268; offset < 480; offset += 22)
    {
        lattice.push(`M${offset} 0 L${offset + 268} 268 M${offset} 0 L${offset - 268} 268`);
    }
    return `
        <clipPath id="cardInside"><rect x="18" y="18" width="156" height="232" rx="8"/></clipPath>
        <rect width="192" height="268" rx="18" fill="url(#rose)"/><rect x="4" y="4" width="184" height="260" rx="14" fill="url(#midnight)"/>
        <rect x="18" y="18" width="156" height="232" rx="8" fill="#0C1024" stroke="#E9C9A6" stroke-width="2"/>
        <path clip-path="url(#cardInside)" d="${lattice.join(' ')}" stroke="#E9C9A6" stroke-opacity="0.3" stroke-width="1.2" fill="none"/>
        <circle cx="96" cy="134" r="44" fill="url(#rose)"/><circle cx="96" cy="134" r="41" fill="url(#wine)"/>
        <text x="93" y="148" text-anchor="middle" font-family="Playfair" font-style="italic" font-weight="800" font-size="42" letter-spacing="-2" fill="url(#rose)">NR</text>`;
}

function coin()
{
    return `
        <circle cx="50" cy="50" r="47" fill="url(#rose)" filter="url(#relief)"/><circle cx="50" cy="50" r="39" fill="none" stroke="#6B4127" stroke-opacity="0.6" stroke-width="1.4"/>
        <circle cx="50" cy="50" r="37" fill="#D9AE84"/>
        <g transform="translate(23 22) scale(0.54)"><path d="${paths.spade}" fill="url(#rose)" stroke="#6B4127" stroke-width="3" filter="url(#relief)"/></g>
        <path d="M14 40 A38 38 0 0 1 58 13 A48 48 0 0 0 14 40 Z" fill="#fff" opacity="0.4"/>`;
}

function panel()
{
    return `
        <defs><linearGradient id="panelFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1A2145"/><stop offset="1" stop-color="#090C1C"/></linearGradient></defs>
        ${rounded(256, 256, 30, 1.5, 'fill="url(#panelFill)" fill-opacity="0.985" stroke="url(#rose)" stroke-width="3"')}
        ${rounded(256, 256, 30, 12, 'fill="none" stroke="#E9C9A6" stroke-opacity="0.4" stroke-width="1.5"')}`;
}

const pill = rounded(256, 128, 64, 1.5, 'fill="#0C1024" stroke="#B7845B" stroke-width="3"');
const ringButton = rounded(128, 128, 64, 1.5, 'fill="#0C1024" stroke="#E9C9A6" stroke-width="3"');

export const scenery = [
    ['Environment/bg', 1920, 1080, room(), 'jpg'],
    ['Environment/safe_room', 1920, 1280, safeRoom(), 'jpg'],
    ['Environment/booth', 1272, 904, booth()],
    ['Environment/logo', 800, 200, logo()],
    ['Environment/reel_housing', 512, 512, frame()],
    ['Environment/safe_door', 1024, 1024, `<g transform="scale(10.24)">${safeDoor()}</g>`],
    ['Environment/rotor', 1024, 1024, `<g transform="scale(10.24)">${rotor()}</g>`],
    ['UI/cell', 392, 364, cell()],
    ['UI/window_shadow', 128, 128, windowShadow()],
    ['UI/spin_rotor', 512, 512, `<g transform="scale(5.12)">${rotor()}</g>`],
    ['UI/spin_face', 384, 384, `<g transform="scale(3.84)">${spinFace()}</g>`],
    ['UI/spin_shadow', 256, 256, '<defs><radialGradient id="drop"><stop offset="0.66" stop-color="#000" stop-opacity="0.6"/><stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient></defs><circle cx="128" cy="128" r="128" fill="url(#drop)"/>'],
    ['UI/spin_light', 256, 256, '<defs><linearGradient id="fall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF4E6" stop-opacity="0.32"/><stop offset="0.5" stop-color="#FFF4E6" stop-opacity="0"/><stop offset="0.5" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.45"/></linearGradient></defs><circle cx="128" cy="128" r="124" fill="url(#fall)"/>'],
    ['UI/safe', 256, 320, '<g transform="translate(0 16) scale(2.56)">' + safe() + '</g>'],
    ['UI/detective', 256, 192, `<g transform="scale(2)">${detective()}</g>`],
    ['UI/card_back', 192, 268, cardBack()],
    ['UI/coin', 256, 256, `<g transform="scale(2.56)">${coin()}</g>`],
    ['UI/panel', 256, 256, panel()],
    ['UI/card', 128, 128, rounded(128, 128, 18, 1, 'fill="#10152E" fill-opacity="0.95" stroke="#8A6244" stroke-width="2"')],
    ['UI/pill', 256, 128, pill],
    ['UI/pill_wine', 256, 128, rounded(256, 128, 64, 1.5, 'fill="#2A0611" stroke="#D9AE84" stroke-width="3"')],
    ['UI/ring', 128, 128, ringButton],
    ['UI/plaque', 128, 128, rounded(128, 128, 18, 1, 'fill="#FFFFFF"')],
    ['UI/plaque_edge', 128, 128, rounded(128, 128, 18, 1.5, 'fill="none" stroke="url(#rose)" stroke-width="3"')],
    ['UI/bar_fill', 64, 16, '<defs><linearGradient id="fill"><stop offset="0" stop-color="#8E1530"/><stop offset="1" stop-color="#FFDDB8"/></linearGradient></defs><rect width="64" height="16" fill="url(#fill)"/>'],
];
