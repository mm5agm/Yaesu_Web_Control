import test from 'node:test';
import assert from 'node:assert/strict';
import { SdrSpectrumPipeline } from '../../wwwroot/js/sdr/sdr-spectrum-pipeline.js';

test('SdrSpectrumPipeline dispatches DataOffsetHz, DataShiftHz, and RttyShiftHz via WsUpdatePipeline', () => {
  const pipe = new SdrSpectrumPipeline();

  const offsets = [];
  const shifts = [];
  const rttys = [];
  pipe.onDataOffsetHz((v) => offsets.push(v));
  pipe.onDataShiftHz((v) => shifts.push(v));
  pipe.onRttyShiftHz((v) => rttys.push(v));

  pipe._pipeline.handleMessage({ property: 'DataOffsetHz', value: 0 });
  pipe._pipeline.handleMessage({ property: 'DataOffsetHz', value: 1500 });
  pipe._pipeline.handleMessage({ property: 'DataOffsetHz', value: -1500 });
  pipe._pipeline.handleMessage({ property: 'DataShiftHz', value: 1000 });
  pipe._pipeline.handleMessage({ property: 'RttyShiftHz', value: 425 });
  pipe._pipeline.handleMessage({ property: 'RttyShiftHz', value: 170 });

  assert.deepEqual(offsets, [0, 1500, -1500]);
  assert.deepEqual(shifts, [1000]);
  assert.deepEqual(rttys, [425, 170]);
});

test('SdrSpectrumPipeline ignores invalid menu offset values', () => {
  const pipe = new SdrSpectrumPipeline();

  const offsets = [];
  const shifts = [];
  const rttys = [];
  pipe.onDataOffsetHz((v) => offsets.push(v));
  pipe.onDataShiftHz((v) => shifts.push(v));
  pipe.onRttyShiftHz((v) => rttys.push(v));

  pipe._pipeline.handleMessage({ property: 'DataOffsetHz', value: 'not-a-number' });
  pipe._pipeline.handleMessage({ property: 'DataShiftHz', value: NaN });
  pipe._pipeline.handleMessage({ property: 'RttyShiftHz', value: 0 });
  pipe._pipeline.handleMessage({ property: 'RttyShiftHz', value: -170 });

  assert.deepEqual(offsets, []);
  assert.deepEqual(shifts, []);
  assert.deepEqual(rttys, []);
});
