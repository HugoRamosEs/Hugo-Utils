// Exercise real Electron windows and IPC while isolating all external side effects.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const Module = require('node:module');
const { once } = require('node:events');
const electron = require('electron');
const { app, BrowserWindow, session } = electron;
const temporaryDirectory = fs.mkdtempSync(path.join(os.tmpdir(), 'hugo-utils-smoke-'));
app.setPath('userData', temporaryDirectory);
app.setPath('sessionData', temporaryDirectory);
const fixtureSettings = path.join(temporaryDirectory, 'settings.env');
fs.copyFileSync(path.resolve('settings.env.example'), fixtureSettings);
const originalSettings = path.resolve('settings.env');
const mapFile = file => typeof file === 'string' && path.resolve(file) === originalSettings ? fixtureSettings : file;
const isolatedFs = { ...fs, promises: { ...fs.promises } };
for (const name of ['readFileSync', 'writeFileSync', 'existsSync']) {
    isolatedFs[name] = (file, ...args) => fs[name](mapFile(file), ...args);
}
for (const name of ['readFile', 'writeFile']) {
    isolatedFs.promises[name] = (file, ...args) => fs.promises[name](mapFile(file), ...args);
}
const commands = [];
const notifications = [];
const trays = [];
let selectedFile = { canceled: true, filePaths: [] };
let lastDialogOptions;
assert.equal(typeof require('@vscode/sudo-prompt').exec, 'function');
assert.equal(typeof require('tplink-smarthome-api').Client, 'function');
const load = Module._load;
Module._load = function (name, parent, isMain) {
    if (name === 'fs') return isolatedFs;
    if (name === 'child_process') return {
        exec(command, callback) { commands.push(command); callback(null, '', ''); },
        spawn() { throw new Error('The smoke test must not move the mouse.'); }
    };
    if (name === '@vscode/sudo-prompt') return {
        exec() { throw new Error('The smoke test must not elevate commands.'); }
    };
    if (name === 'electron') return {
        ...electron,
        BrowserWindow: class extends BrowserWindow {
            constructor(options) { super({ ...options, show: false }); }
        },
        Tray: class extends electron.Tray {
            constructor(...args) { super(...args); trays.push(this); }
        },
        Notification: class {
            constructor(options) { notifications.push(options); }
            show() {}
        },
        dialog: { ...electron.dialog, async showOpenDialog(options) {
            lastDialogOptions = options;
            return selectedFile;
        } }
    };
    return load.call(this, name, parent, isMain);
};

async function openWindow(launch) {
    const oldWindows = new Set(BrowserWindow.getAllWindows());
    launch();
    const window = BrowserWindow.getAllWindows().find(item => !oldWindows.has(item));
    assert.ok(window, 'Feature creates a window');
    if (window.webContents.isLoading()) await once(window.webContents, 'did-finish-load');
    assert.equal(window.isVisible(), false);
    return window;
}

const timeout = setTimeout(() => {
    console.error('Electron smoke test timed out');
    app.exit(1);
}, 30000);

require('../src/main');
app.whenReady().then(async () => {
    assert.equal(process.versions.electron, require('../package.json').dependencies.electron);
    assert.equal(trays.length, 1, 'Main process initializes the tray');

    const randomizer = await openWindow(require('../src/functions/apps/randomizer/randomizer').launchRandomizer);
    assert.equal(await randomizer.webContents.executeJavaScript(`
        document.getElementById('newOption').value = 'Only choice';
        addOption();
        pickRandom().then(() => document.getElementById('result').textContent);
    `), 'Only choice');
    randomizer.destroy();

    const noIdle = await openWindow(require('../src/functions/noIdle/noIdle').noIdle);
    const screens = await noIdle.webContents.executeJavaScript(`
        new Promise(resolve => {
            ipcRenderer.once('available-screens', (_, value) => resolve(value));
            ipcRenderer.send('get-available-screens');
        });
    `);
    assert.ok(screens.length > 0);
    assert.equal(screens[0].isPrimary, true);
    noIdle.destroy();

    const settings = await openWindow(require('../src/functions/settings/settings').launchSettings);
    const config = await settings.webContents.executeJavaScript(`ipcRenderer.invoke('get-settings')`);
    assert.equal(config.MENU_NO_IDLE, 'true');
    assert.equal(await settings.webContents.executeJavaScript(`ipcRenderer.invoke('select-file')`), '');
    selectedFile = { canceled: false, filePaths: [path.join(temporaryDirectory, 'sample.exe')] };
    assert.equal(await settings.webContents.executeJavaScript(`ipcRenderer.invoke('select-file')`), selectedFile.filePaths[0]);
    await settings.webContents.executeJavaScript(`ipcRenderer.invoke('select-file')`);
    assert.equal(lastDialogOptions.defaultPath, temporaryDirectory);
    assert.equal(JSON.parse(fs.readFileSync(path.join(temporaryDirectory, 'file-dialog-directory.json'))), temporaryDirectory);
    assert.equal(await settings.webContents.executeJavaScript(`ipcRenderer.invoke('save-settings', ${JSON.stringify({ ...config, MENU_NO_IDLE: 'false' })})`), true);
    assert.match(fs.readFileSync(fixtureSettings, 'utf8'), /MENU_NO_IDLE="false"/);
    assert.equal(await settings.webContents.executeJavaScript(`ipcRenderer.invoke('reset-settings')`), true);
    assert.match(fs.readFileSync(fixtureSettings, 'utf8'), /MENU_NO_IDLE="true"/);
    settings.destroy();

    const timer = await openWindow(require('../src/functions/shutdownTimer/shutdownTimer').customShutdownTimer);
    await timer.webContents.executeJavaScript(`
        document.getElementById('hours').value = 1;
        document.getElementById('minutes').value = 2;
        document.getElementById('custom_timer').dispatchEvent(new Event('submit', { cancelable: true }));
    `);
    // IPC send is asynchronous relative to executeJavaScript's result.
    await new Promise(resolve => setTimeout(resolve, 50));
    assert.ok(commands.includes('shutdown -s -t 3720'));
    require('../src/functions/shutdownTimer/shutdownTimer').shutdownTimer(0);
    assert.ok(commands.includes('shutdown -a'));

    const converter = await openWindow(require('../src/functions/apps/imgConverter/imgConverter').launchImageConverter);
    for (const format of ['png', 'jpeg', 'webp']) {
        const destination = path.join(temporaryDirectory, `converted.${format}`);
        const download = new Promise((resolve, reject) => {
            session.defaultSession.once('will-download', (_event, item) => {
                item.setSavePath(destination);
                item.once('done', (_event, state) => state === 'completed' ? resolve() : reject(new Error(state)));
            });
        });
        await converter.webContents.executeJavaScript(`(async () => {
            const canvas = document.createElement('canvas');
            canvas.width = 4; canvas.height = 4;
            const blob = await new Promise(resolve => canvas.toBlob(resolve));
            const files = new DataTransfer();
            files.items.add(new File([blob], 'input.png', { type: 'image/png' }));
            document.getElementById('fileInput').files = files.files;
            document.getElementById('outputFormat').value = ${JSON.stringify(format)};
            document.getElementById('outputWidth').value = 8;
            document.getElementById('outputHeight').value = 6;
            document.getElementById('converter').dispatchEvent(new Event('submit', { cancelable: true }));
        })()`);
        await download;
        assert.ok(fs.statSync(destination).size > 0);
        const dimensions = await converter.webContents.executeJavaScript(`new Promise((resolve, reject) => {
            const image = new Image();
            image.onload = () => resolve([image.width, image.height]);
            image.onerror = reject;
            image.src = 'data:image/${format};base64,${fs.readFileSync(destination).toString('base64')}';
        })`);
        assert.deepEqual(dimensions, [8, 6]);
    }
    converter.destroy();
    console.log(`Electron ${process.versions.electron}: startup, tray, randomizer, No Idle screens, settings, dialogs, shutdown IPC and PNG/JPEG/WebP conversion passed.`);
    clearTimeout(timeout);
    // Chromium may still hold files in this temporary profile until process exit.
    console.log(`Isolated test profile: ${temporaryDirectory}`);
    app.quit();
}).catch(error => {
    console.error(error);
    clearTimeout(timeout);
    app.exit(1);
});
