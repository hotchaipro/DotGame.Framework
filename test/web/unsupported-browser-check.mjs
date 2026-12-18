// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.
//
// A browser that can't run the game isn't a crash, and isn't reported: the page tells the player, and
// records nothing for a crash reporter to send. Runs the page in headless Edge or Chrome twice, once
// without WebGL 2 and once without WebAssembly SIMD, and checks that the message shows and that no
// crash is stored.
//
// Serves a web publish itself:
//   node test/web/unsupported-browser-check.mjs <publish folder> [scripts folder]
// The publish folder is `dotnet publish sample/webgl -c Release -o <folder>`'s output. A scripts
// folder serves its _dotgame/*.js in place of the publish's (to run an earlier version's against the
// same publish). Exits nonzero if a check fails.
import { createServer } from 'node:http';
import { existsSync, readFileSync, statSync } from 'node:fs';
import { extname, join } from 'node:path';

import { findBrowser, launchBrowser } from './headless-browser.mjs';

const publish = process.argv[2];
const scripts = process.argv[3];
if (!publish) {
    console.error('Usage: node test/web/unsupported-browser-check.mjs <publish folder> [scripts folder]');
    process.exit(2);
}
const root = existsSync(join(publish, 'wwwroot')) ? join(publish, 'wwwroot') : publish;
if (!findBrowser()) {
    console.error('No browser found: set BROWSER to one with the DevTools protocol.');
    process.exit(2);
}

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const Types = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm', '.css': 'text/css', '.png': 'image/png', '.webp': 'image/webp' };

// What each run takes away from the page before its scripts run
const Missing = {
    'WebGL 2': `{
        const getContext = HTMLCanvasElement.prototype.getContext;
        HTMLCanvasElement.prototype.getContext = function (type, ...rest) {
            return (type === 'webgl2') ? null : getContext.call(this, type, ...rest);
        };
    }`,
    'WebAssembly SIMD': 'WebAssembly.validate = () => false;',
};

function serve() {
    const server = createServer((request, response) => {
        const path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
        let file = join(root, path.endsWith('/') ? `${path}index.html` : path);
        const script = scripts && /^\/_dotgame\/([\w-]+)(?:\.[a-z0-9]+)?\.js$/.exec(path);
        if (script && existsSync(join(scripts, `${script[1]}.js`))) {
            file = join(scripts, `${script[1]}.js`);
        }
        if (!existsSync(file) || !statSync(file).isFile()) {
            response.writeHead(404).end();
            return;
        }

        let bytes = readFileSync(file);
        if (scripts && file.endsWith('.html')) {
            // NOTE: The page names its scripts' hashes, which other scripts don't have
            bytes = Buffer.from(bytes.toString('utf8')
                .replace(/\s+integrity="[^"]*"/g, '')
                .replace(/"integrity":\s*\{[^}]*\}/, '"integrity": {}'));
        }
        const compressed = file.endsWith('.br');
        const headers = {
            'Content-Type': Types[extname(compressed ? file.slice(0, -3) : file)] || 'application/octet-stream',
            'Content-Length': bytes.length,
            'Cache-Control': 'no-store',
        };
        if (compressed) {
            headers['Content-Encoding'] = 'br';
        }
        response.writeHead(200, headers).end(bytes);
    });
    return new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve({ server, port: server.address().port })));
}

async function run(missing) {
    const host = await serve();
    const { port, stop } = await launchBrowser({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--window-size=800,600'] });
    try {
        let target;
        for (let i = 0; (i < 40) && !target; i++) {
            await sleep(250);
            try {
                target = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find((t) => t.type === 'page');
            } catch { /* not up yet */ }
        }
        const ws = new WebSocket(target.webSocketDebuggerUrl);
        await new Promise((resolve) => { ws.onopen = resolve; });
        let id = 0;
        const pending = new Map();
        ws.onmessage = (event) => {
            const message = JSON.parse(event.data);
            if (message.id && pending.has(message.id)) {
                pending.get(message.id)(message.result);
                pending.delete(message.id);
            }
        };
        const send = (method, params = {}) => new Promise((resolve) => {
            const n = ++id;
            pending.set(n, resolve);
            ws.send(JSON.stringify({ id: n, method, params }));
        });
        const evaluate = async (expression) => (await send('Runtime.evaluate', { expression, returnByValue: true }))?.result?.value;

        await send('Runtime.enable');
        await send('Page.enable');
        await send('Page.addScriptToEvaluateOnNewDocument', { source: Missing[missing] });
        await send('Page.navigate', { url: `http://127.0.0.1:${host.port}/` });

        let state = null;
        for (let i = 0; (i < 120) && !state; i++) {
            await sleep(250);
            state = await evaluate(`document.getElementById('dg-unsupported-backdrop') ? 'unsupported message'
                : document.querySelector('.dg-crash-backdrop') ? 'crash dialog'
                : (globalThis.dgFrameStats && dgFrameStats().frames > 30) ? 'game running' : null`);
        }

        // A report would be on its way by now: it's stored before the message shows
        await sleep(500);
        const stored = await evaluate("JSON.parse(localStorage.getItem('dgCrashReports') || '[]').map((r) => `${r.title}: ${r.summary}`)");
        return { state: state || 'nothing after 30 seconds', stored: stored || [] };
    } finally {
        stop();
        host.server.closeAllConnections();
        host.server.close();
    }
}

let failures = 0;
function check(name, passed, detail) {
    failures += passed ? 0 : 1;
    console.log(`${passed ? 'ok  ' : 'FAIL'} ${name}${detail ? `: ${detail}` : ''}`);
}

for (const missing of Object.keys(Missing)) {
    const result = await run(missing);
    console.log(`a browser without ${missing}: ${result.state}, ${result.stored.length} crash(es) stored`);
    check(`without ${missing}, the player is told the browser can't run the game`, result.state === 'unsupported message', result.state);
    check(`and nothing is stored to report`, result.stored.length === 0, result.stored[0]);
}

process.exit(failures ? 1 : 0);
