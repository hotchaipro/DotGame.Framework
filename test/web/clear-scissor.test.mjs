// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

// Run with: node --test test/web
//
// A clear fills the whole target whatever the scissor, as on the other platforms, though GL's clears
// only inside it; and the scissor still limits what's drawn after it.

import assert from 'node:assert/strict';
import test from 'node:test';

const ORIGIN = 'https://game.example/';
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

const { setupGraphics } = await import(new URL('../../platform/webgl/wwwroot/_dotgame/graphics.js', import.meta.url).href);

// The opcodes, as in graphics.js
const CLEAR = [3, 1, 0, 0, 1];
const SET_SCISSOR = [4, 0, 0, 4, 4];
const DISABLE_SCISSOR = [5];

const SCISSOR_TEST = 0x0C11;

// A GL context that knows only whether its scissor is on, and whether it was at each clear
function fakeContext() {
    const state = { isScissorEnabled: false, clears: [] };
    const gl = new Proxy({
        SCISSOR_TEST,
        canvas: { width: 8, height: 8 },
        drawingBufferWidth: 8,
        drawingBufferHeight: 8,
        enable(what) {
            if (what === SCISSOR_TEST) {
                state.isScissorEnabled = true;
            }
        },
        disable(what) {
            if (what === SCISSOR_TEST) {
                state.isScissorEnabled = false;
            }
        },
        clear() {
            state.clears.push(state.isScissorEnabled);
        },
    }, { get: (target, name) => (name in target) ? target[name] : () => ({}) });
    return { gl, state };
}

function run(renderer, ...commands) {
    const words = new Float32Array(commands.flat());
    renderer.execute(new Uint8Array(0), 0, new Uint8Array(words.buffer), words.length);
}

function newRenderer() {
    const { gl, state } = fakeContext();
    const graphics = setupGraphics();
    return { renderer: new graphics.FrameRenderer(gl, graphics, {}), state };
}

test('a clear under a scissor is the whole target\'s, and the scissor stays on', () => {
    const { renderer, state } = newRenderer();
    run(renderer, SET_SCISSOR, CLEAR);
    assert.deepEqual(state.clears, [false]);
    assert.equal(state.isScissorEnabled, true);
});

test('so is one in a later frame, with the scissor still set', () => {
    const { renderer, state } = newRenderer();
    run(renderer, SET_SCISSOR);
    run(renderer, CLEAR);
    assert.deepEqual(state.clears, [false]);
    assert.equal(state.isScissorEnabled, true);
});

test('a clear with no scissor turns none on', () => {
    const { renderer, state } = newRenderer();
    run(renderer, SET_SCISSOR, DISABLE_SCISSOR, CLEAR);
    assert.deepEqual(state.clears, [false]);
    assert.equal(state.isScissorEnabled, false);
});
