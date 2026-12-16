import test from 'node:test';
import assert from 'node:assert/strict';
import { toVec, viewAxes, toView, fromView, arch } from '../../js/spotmap/globe-view.js';

const near = (a, b, what) => assert.ok(Math.abs(a - b) < 1e-9, `${what}: ${a} is not ${b}`);

test('the middle of the globe is the place it is turned to', () => {
    for (const [lat, lon] of [[0, 0], [55, -4], [-34, 151], [89, 180]]) {
        const [x, y, z] = toView(viewAxes(lat, lon), toVec(lat, lon));
        near(x, 0, 'x'); near(y, 0, 'y'); near(z, 1, 'z');
    }
});

test('north is up, east is right, and the far side is behind', () => {
    const a = viewAxes(20, 30);
    assert.ok(toView(a, toVec(40, 30))[1] > 0);
    assert.ok(toView(a, toVec(20, 50))[0] > 0);
    near(toView(a, toVec(90, 0))[0], 0, 'the pole is straight up');
    near(toView(a, toVec(-20, -150))[2], -1, 'the antipode');
});

test('a click finds the place that was drawn there', () => {
    const a = viewAxes(35, -100);
    for (const [lat, lon] of [[35, -100], [10, -60], [70, 170], [51, -2.5]]) {
        const [x, y, z] = toView(a, toVec(lat, lon));
        assert.ok(z > 0);
        const [la, lo] = fromView(a, x, y);
        assert.ok(Math.abs(la - lat) < 1e-6 && Math.abs(lo - lon) < 1e-6);
    }
    assert.equal(fromView(a, 0.9, 0.9), null, 'space, not the Earth');
});

test('a path leaves and lands on the ground, and stands higher the longer it is', () => {
    near(arch(0, 64, 2), 0, 'start');
    near(arch(64, 64, 2), 0, 'end');
    assert.ok(arch(32, 64, 2) > arch(32, 64, 0.2));
    assert.ok(arch(32, 64, 6) <= 0.22);
});
