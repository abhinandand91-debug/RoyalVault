// Renders the Noir Riviera art into Assets/RoyalVault/Art/Noir with headless Chrome.
// Usage: node Tools/NoirArt/build.mjs [parts of names]   (set CHROME to use another Chrome)
import { spawn } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { defs } from './defs.mjs';
import { scenery } from './scenery.mjs';
import { symbols } from './symbols.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const output = join(root, 'Assets/RoyalVault/Art/Noir');
const fonts = join(root, 'Assets/RoyalVault/Fonts');
const chromePath = process.env.CHROME || '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const symbolSize = 504;

// Symbols leave a small margin so the blurred copy and the shadow stay inside
function symbolArt(drawing, blurred)
{
    const scaled = `<g transform="translate(${symbolSize * 0.05} ${symbolSize * 0.04}) scale(${symbolSize * 0.009})">${drawing}</g>`;
    return blurred ? `<defs><filter id="speed" x="-10%" y="-30%" width="120%" height="160%"><feGaussianBlur stdDeviation="1.5 26"/></filter></defs><g filter="url(#speed)">${scaled}</g>` : scaled;
}

function allArt()
{
    const art = [...scenery];
    for (const [id, drawing] of Object.entries(symbols))
    {
        art.push([`Symbols/${id}`, symbolSize, symbolSize, symbolArt(drawing, false)]);
        art.push([`Symbols/Blur/${id}`, symbolSize, symbolSize, symbolArt(drawing, true)]);
    }
    return art;
}

function pageFor(width, height, svg)
{
    const face = (family, file, style) => `@font-face{font-family:${family};src:url("${pathToFileURL(join(fonts, file))}");font-style:${style};font-weight:400 900}`;
    return `<!doctype html><meta charset="utf-8"><style>${face('Playfair', 'PlayfairDisplay.ttf', 'normal')}${face('Playfair', 'PlayfairDisplay-Italic.ttf', 'italic')}${face('Cinzel', 'Cinzel-Regular.ttf', 'normal')}
        html,body{margin:0;background:transparent}svg{display:block}</style><svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}"><defs>${defs}</defs>${svg}</svg>`;
}

function wait(milliseconds)
{
    return new Promise(done => setTimeout(done, milliseconds));
}

// Chrome prints its DevTools address once it is ready
function debuggerAddress(chrome)
{
    return new Promise((done, fail) =>
    {
        let text = '';
        chrome.stderr.on('data', data =>
        {
            text += data;
            const match = text.match(/ws:\/\/[^\s]+/);
            if (match)
            {
                done(match[0]);
            }
        });
        chrome.on('exit', () => fail(new Error('Chrome stopped: ' + text)));
    });
}

async function connect(address)
{
    const port = new URL(address).port;
    const targets = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
    const socket = new WebSocket(targets.find(target => target.type === 'page').webSocketDebuggerUrl);
    await new Promise(done => socket.addEventListener('open', done));
    const pending = new Map();
    let lastId = 0;
    socket.addEventListener('message', event =>
    {
        const message = JSON.parse(event.data);
        if (pending.has(message.id))
        {
            pending.get(message.id)(message);
            pending.delete(message.id);
        }
    });
    return (method, params = {}) => new Promise((done, fail) =>
    {
        lastId++;
        pending.set(lastId, message => message.error ? fail(new Error(method + ': ' + message.error.message)) : done(message.result));
        socket.send(JSON.stringify({ id: lastId, method, params }));
    });
}

async function render(send, workFolder, [name, width, height, svg, format = 'png'])
{
    const page = join(workFolder, 'page.html');
    writeFileSync(page, pageFor(width, height, svg));
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
    await send('Page.navigate', { url: pathToFileURL(page).href });
    await wait(60);
    const check = 'new Promise(done => { const ready = () => document.fonts.ready.then(() => requestAnimationFrame(() => requestAnimationFrame(() => done([...document.fonts].filter(font => font.status === "error").length)))); document.readyState === "complete" ? ready() : addEventListener("load", ready); })';
    const loaded = await send('Runtime.evaluate', { expression: check, awaitPromise: true, returnByValue: true });
    if (loaded.result.value !== 0)
    {
        throw new Error(name + ': a font did not load');
    }

    const options = format === 'jpg' ? { format: 'jpeg', quality: 93 } : { format: 'png' };
    const shot = await send('Page.captureScreenshot', { ...options, clip: { x: 0, y: 0, width, height, scale: 1 } });
    const file = join(output, `${name}.${format}`);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, Buffer.from(shot.data, 'base64'));
}

const wanted = process.argv.slice(2);
const workFolder = mkdtempSync(join(tmpdir(), 'noir-art-'));
const chrome = spawn(chromePath, ['--headless=new', '--remote-debugging-port=0', '--hide-scrollbars', '--allow-file-access-from-files', `--user-data-dir=${join(workFolder, 'profile')}`, 'about:blank']);
try
{
    const send = await connect(await debuggerAddress(chrome));
    await send('Emulation.setDefaultBackgroundColorOverride', { color: { r: 0, g: 0, b: 0, a: 0 } });
    const art = allArt().filter(([name]) => wanted.length === 0 || wanted.some(part => name.includes(part)));
    for (const piece of art)
    {
        await render(send, workFolder, piece);
    }
    console.log(`Rendered ${art.length} pictures into ${output}`);
}
finally
{
    chrome.removeAllListeners('exit');
    const closed = new Promise(done => chrome.on('exit', done));
    chrome.kill();
    await closed;
    rmSync(workFolder, { recursive: true, force: true, maxRetries: 5 });
}
