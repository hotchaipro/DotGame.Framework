// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.
//
// A connection that drops while the page downloads the runtime isn't a crash. The runtime's wasm is
// compiled as it streams in, so its request has succeeded (its headers came) before its body fails:
// the page goes on from where the body stopped, fetched again, and once its retries are spent asks
// the player to check their connection, with no crash dialog.
//
// Serves a web publish itself, cutting the runtime wasm's connection partway through its body:
//   node test/web/dropped-download-check.mjs <publish folder> [scripts folder]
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
    console.error('Usage: node test/web/dropped-download-check.mjs <publish folder> [scripts folder]');
    process.exit(2);
}
const root = existsSync(join(publish, 'wwwroot')) ? join(publish, 'wwwroot') : publish;
if (!findBrowser()) {
    console.error('No browser found: set BROWSER to one with the DevTools protocol.');
    process.exit(2);
}

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const Types = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm', '.css': 'text/css', '.png': 'image/png', '.webp': 'image/webp' };
const DroppedFile = /\/_framework\/dotnet\.native\.[^/]*\.wasm\.br$/;
const BytesBeforeDrop = 64 * 1024;

// drops: how many of the runtime wasm's requests lose their connection partway
function serve(drops) {
    let dropped = 0;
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
        response.writeHead(200, headers);

        if (DroppedFile.test(path) && (dropped < drops) && (bytes.length > BytesBeforeDrop)) {
            dropped += 1;
            response.write(bytes.subarray(0, BytesBeforeDrop));
            setTimeout(() => request.socket.destroy(), 200);
            return;
        }
        response.end(bytes);
    });
    return new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve({ server, port: server.address().port, dropped: () => dropped })));
}

async function run(drops) {
    const host = await serve(drops);
    const { port, stop } = await launchBrowser({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--window-size=800,600'] });
    const lines = [];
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
            if (message.method === 'Runtime.consoleAPICalled') {
                lines.push(message.params.args.map((arg) => arg.value ?? arg.description).join(' '));
            } else if (message.id && pending.has(message.id)) {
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
        await send('Page.navigate', { url: `http://127.0.0.1:${host.port}/?dgTrace=1` });

        // The retries take 7 seconds of the page being visible and online
        let state = null;
        for (let i = 0; (i < 120) && !state; i++) {
            await sleep(250);
            state = await evaluate(`document.getElementById('dg-connection-backdrop') ? 'connection message'
                : document.querySelector('.dg-crash-backdrop') ? 'crash dialog'
                : (globalThis.dgFrameStats && dgFrameStats().frames > 30) ? 'game running' : null`);
        }
        return {
            state: state || 'nothing after 30 seconds',
            dropped: host.dropped(),
            unhandled: lines.filter((line) => line.includes('7d90a4e6')),
            resumed: lines.filter((line) => line.includes('3c7a51ea')).length,
        };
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

const always = await run(Infinity);
console.log(`every request of the runtime wasm dropped partway (${always.dropped} dropped): ${always.state}`);
for (const line of always.unhandled) {
    console.log(`  ${line}`);
}
check('a connection that keeps dropping asks the player to try again', always.state === 'connection message', always.state);
check('and isn\'t an unhandled error', always.unhandled.length === 0, always.unhandled[0]);

const once = await run(1);
console.log(`the runtime wasm's first request dropped partway: ${once.state}, ${once.resumed} resumed`);
for (const line of once.unhandled) {
    console.log(`  ${line}`);
}
check('a connection that drops once goes on, and the game starts', once.state === 'game running', once.state);

process.exit(failures ? 1 : 0);
