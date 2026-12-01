// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

// Run with: node --test test/web
//
// A download whose connection drops after its headers came (content.js's fetchWithRetry): the body
// goes on from where it stopped, fetched again, so what reads it (the runtime compiling its wasm as
// it streams in, the loader reading an assembly) never sees the network's TypeError, which Safari
// passes on as a new TypeError naming no request.

import assert from 'node:assert/strict';
import test from 'node:test';

const ORIGIN = 'https://game.example/';
const moduleUrl = new URL('../../platform/webgl/wwwroot/_dotgame/content.js', import.meta.url).href;

const storage = { getItem: () => null, setItem: () => { }, removeItem: () => { } };
globalThis.window = globalThis;
globalThis.localStorage = storage;
globalThis.location = { href: ORIGIN, search: '', hostname: 'game.example', origin: 'https://game.example' };
globalThis.document = {
    baseURI: ORIGIN,
    hidden: false,
    addEventListener() { },
    removeEventListener() { },
    querySelector: () => null,
    querySelectorAll: () => [],
};

// Each fetch takes the next of the current test's responses
let responses = [];
let fetched = 0;
globalThis.fetch = async () => {
    fetched += 1;
    const next = responses.shift();
    if (next instanceof Error) {
        throw next;
    }
    return next();
};

const { fetchWithRetry } = await import(moduleUrl);

const WASM = `${ORIGIN}_framework/dotnet.native.gdxe.wasm`;
const file = Uint8Array.from({ length: 64 }, (_, i) => i);

// A response whose body sends `chunks` (lengths), then fails as a dropped connection does,
// or ends when `fails` is false
function body(chunks, fails = true, headers = {}) {
    return () => {
        let offset = 0;
        let index = 0;
        const stream = new ReadableStream({
            pull(controller) {
                if (index < chunks.length) {
                    const end = offset + chunks[index++];
                    controller.enqueue(file.slice(offset, end));
                    offset = end;
                } else if (fails) {
                    controller.error(new TypeError('Load failed'));
                } else {
                    controller.close();
                }
            },
        });
        return new Response(stream, { headers });
    };
}

async function readAll(response) {
    return new Uint8Array(await response.arrayBuffer());
}

test('a body that fails partway goes on from where it stopped', async () => {
    fetched = 0;
    responses = [body([10, 6]), body([5, 20, 39], false)];
    const response = await fetchWithRetry(WASM, { cache: 'no-cache' });
    assert.deepEqual(await readAll(response), file);
    assert.equal(fetched, 2);
});

test('a body read in the fetch\'s own read callback goes on too', async () => {
    fetched = 0;
    responses = [body([30]), body([64], false)];
    const bytes = await fetchWithRetry(WASM, undefined, readAll);
    assert.deepEqual(bytes, file);
    assert.equal(fetched, 2);
});

test('a body fails again, and the request fails once, before it comes', async () => {
    fetched = 0;
    responses = [body([8]), new TypeError('Load failed'), body([16, 4]), body([64], false)];
    assert.deepEqual(await readAll(await fetchWithRetry(WASM)), file);
    assert.equal(fetched, 4);
});

test('the body keeps its headers', async () => {
    fetched = 0;
    responses = [body([64], false, { 'Content-Type': 'application/wasm', 'Content-Encoding': 'br' })];
    const response = await fetchWithRetry(WASM);
    assert.equal(response.headers.get('Content-Type'), 'application/wasm');
    assert.equal(response.headers.get('Content-Encoding'), 'br');
    assert.deepEqual(await readAll(response), file);
});

test('an error that isn\'t the network\'s still fails the body', async () => {
    fetched = 0;
    responses = [() => new Response(new ReadableStream({
        pull(controller) {
            controller.error(new RangeError('not the network'));
        },
    }))];
    const response = await fetchWithRetry(WASM);
    await assert.rejects(readAll(response), RangeError);
    assert.equal(fetched, 1);
});

test('an HTTP error is passed on as it is', async () => {
    fetched = 0;
    responses = [() => new Response('gone', { status: 404 })];
    const response = await fetchWithRetry(WASM);
    assert.equal(response.status, 404);
    assert.equal(fetched, 1);
});
