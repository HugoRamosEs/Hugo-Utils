const { test } = require('node:test');
const assert = require('node:assert/strict');
const { EventEmitter } = require('node:events');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');

function fixture() {
    const ipcMain = new EventEmitter();
    const workers = [];
    const notifications = [];
    const primary = { id: 1, bounds: { x: 0, y: 0, width: 1000, height: 800 } };
    const secondary = { id: 2, bounds: { x: -1000, y: 0, width: 1000, height: 800 } };
    const context = {
        require(name) {
            if (name === 'electron') return { ipcMain, screen: {
                getAllDisplays: () => [secondary, primary],
                getPrimaryDisplay: () => primary,
                dipToScreenPoint: p => ({ x: p.x * 2, y: p.y * 2 })
            } };
            if (name === 'child_process') return { spawn(executable, args, options) {
                const worker = new EventEmitter();
                worker.stderr = new EventEmitter();
                worker.kill = () => { worker.killed = true; };
                Object.assign(worker, { executable, args, options });
                workers.push(worker);
                return worker;
            } };
            if (name.includes('NotificationManager')) return {
                showNotification: (...args) => notifications.push(args)
            };
            return require(name);
        },
        module: { exports: {} }, process, console: { error() {} },
        __dirname: path.resolve('src/functions/noIdle')
    };
    vm.runInNewContext(fs.readFileSync('src/functions/noIdle/noIdle.js', 'utf8'), context);
    return { ipcMain, workers, notifications, stop: context.module.exports.stopNoIdle,
        start: config => ipcMain.emit('start-no-idle', {}, config) };
}

test('all modes retain configuration and convert secondary monitor coordinates', () => {
    for (const mode of ['continuous', 'timed', 'interval']) {
        const f = fixture();
        f.start({ screenIndex: 1, mode, duration: 2, activeDuration: 3, pauseDuration: 4 });
        const worker = f.workers[0];
        const config = JSON.parse(worker.args.at(-1));
        assert.equal(config.x, -200);
        assert.equal(config.y, 960);
        assert.equal(config.mode, mode);
        assert.equal(config.duration, 2);
        assert.equal(config.activeDuration, 3);
        assert.equal(config.pauseDuration, 4);
        assert.equal(worker.options.windowsHide, true);
    }
});

test('replacement and stop terminate helpers without stale close clearing the new helper', () => {
    const f = fixture();
    f.start({ screenIndex: 0, mode: 'continuous' });
    f.start({ screenIndex: 0, mode: 'timed', duration: 1 });
    assert.equal(f.workers[0].killed, true);
    f.workers[0].emit('close', 1);
    f.stop();
    assert.equal(f.workers[1].killed, true);
    assert.equal(f.notifications.length, 0);
});

test('invalid configuration never starts a helper and helper failures notify', () => {
    const f = fixture();
    f.start({ screenIndex: 0, mode: 'timed', duration: -1 });
    assert.equal(f.workers.length, 0);
    f.start({ screenIndex: 0, mode: 'continuous' });
    f.workers[0].stderr.emit('data', Buffer.from('Access denied'));
    f.workers[0].emit('close', 1);
    assert.match(f.notifications.at(-1)[1], /Access denied/);
});
