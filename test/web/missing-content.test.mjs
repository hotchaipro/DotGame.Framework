// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

// Run with: node --test test/web
//
// A content file the host doesn't have (content.js's fetchContent): one the build never listed is the
// game's mistake, which it gets as null, for its FileNotFoundException. One the build listed means the
// page is from an earlier deploy, so the player is asked to reload, and the game waits.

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

let status = 200;
globalThis.fetch = async () => new Response('bytes', { status });

const { fetchContent } = await import(moduleUrl);

const WAITS = Symbol('waits');

// What the fetch comes to, or WAITS if it hasn't in the time it would take to
function outcome(isPublished) {
    return Promise.race([
        fetchContent('Content/Data/level1.json', isPublished),
        new Promise((resolve) => setTimeout(() => resolve(WAITS), 100)),
    ]);
}

for (const missing of [404, 410]) {
    test(`a ${missing} for a file the build doesn't list is null`, async () => {
        status = missing;
        assert.equal(await outcome(false), null);
    });

    test(`a ${missing} for a file the build lists waits behind the message`, async () => {
        status = missing;
        assert.equal(await outcome(true), WAITS);
    });
}

test('a server error waits behind the message, listed or not', async () => {
    status = 500;
    assert.equal(await outcome(false), WAITS);
    assert.equal(await outcome(true), WAITS);
});

test('a file the host has comes back as its bytes, listed or not', async () => {
    status = 200;
    assert.deepEqual(await outcome(false), new TextEncoder().encode('bytes'));
    assert.deepEqual(await outcome(true), new TextEncoder().encode('bytes'));
});
