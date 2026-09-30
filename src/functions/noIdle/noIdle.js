const path = require('path');
const { spawn } = require('child_process');
const NotificationManager = require('../../internal/NotificationManager.js');

const { screen, BrowserWindow, ipcMain } = require('electron');

let activeNoIdleInstance = null;

/**
 * Opens the configuration window for No Idle functionality
 */
function noIdle() {
    let configWindow = new BrowserWindow({
        width: 480,
        height: 510,
        resizable: false,
        icon: path.join(__dirname, '../../img/icons/icon.png'),
        webPreferences: {
            nodeIntegration: true,
            contextIsolation: false
        }
    });

    configWindow.loadFile(path.join(__dirname, './index.html'));
    configWindow.setMenu(null);

    configWindow.on('closed', () => {
        configWindow = null;
    });
}

/**
 * Starts the No Idle functionality with the specified configuration
 * @param {Object} config - Configuration object
 * @param {number} config.screenIndex - Screen index (0 for primary, 1 for secondary)
 * @param {string} config.mode - Mode ('continuous', 'timed', or 'interval')
 * @param {number} [config.duration] - Duration in minutes (for 'timed' mode)
 * @param {number} [config.activeDuration] - Active duration in minutes (for 'interval' mode)
 * @param {number} [config.pauseDuration] - Pause duration in minutes (for 'interval' mode)
 */
function startNoIdle(config) {
    const validMinutes = value => Number.isFinite(value) && value > 0 && value <= 1440;
    if (!config || !Number.isInteger(config.screenIndex) || config.screenIndex < 0 ||
        !['continuous', 'timed', 'interval'].includes(config.mode) ||
        (config.mode === 'timed' && !validMinutes(config.duration)) ||
        (config.mode === 'interval' &&
            (!validMinutes(config.activeDuration) || !validMinutes(config.pauseDuration)))) {
        NotificationManager.showNotification('No Idle', 'Invalid configuration.');
        return;
    }
    // Stop any existing instance
    if (activeNoIdleInstance) {
        stopNoIdle();
    }

    const displays = screen.getAllDisplays();
    const primaryDisplay = screen.getPrimaryDisplay();

    let displayMap = {};
    displayMap[0] = primaryDisplay;

    let secondaryDisplays = displays.filter(display => display.id !== primaryDisplay.id);
    secondaryDisplays.forEach((display, index) => {
        displayMap[index + 1] = display;
    });

    if (config.screenIndex >= Object.keys(displayMap).length) {
        console.error('Screen index out of range.');
        //NotificationManager.showNotification('Error', 'Screen index is out of range.');
        return;
    }

    const selectedDisplay = displayMap[config.screenIndex];

    if (!selectedDisplay) {
        console.error('Selected display not found.');
        //NotificationManager.showNotification('Error', 'No secondary display exists.');
        return;
    }

    // Calculate safe position avoiding Windows taskbar and notification area
    const HORIZONTAL_OFFSET_PERCENTAGE = 0.10;
    const VERTICAL_OFFSET_PERCENTAGE = 0.40;

    const horizontalOffset = Math.floor(selectedDisplay.bounds.width * HORIZONTAL_OFFSET_PERCENTAGE);
    const verticalOffset = Math.floor(selectedDisplay.bounds.height * VERTICAL_OFFSET_PERCENTAGE);

    const initialPosition = {
        x: selectedDisplay.bounds.x + selectedDisplay.bounds.width - horizontalOffset,
        y: selectedDisplay.bounds.y + selectedDisplay.bounds.height - verticalOffset
    };

    // Electron reports DIP coordinates; Windows cursor APIs use physical pixels.
    const position = screen.dipToScreenPoint(initialPosition);
    const workerConfig = { ...config, ...position, parentPid: process.pid };
    const powershell = path.join(process.env.SystemRoot || 'C:\\Windows',
        'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe');
    const worker = spawn(powershell, [
        '-NoLogo', '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
        '-File', path.join(__dirname, 'worker.ps1'),
        '-ConfigJson', JSON.stringify(workerConfig)
    ], { windowsHide: true, stdio: ['ignore', 'ignore', 'pipe'] });

    let errorMessage = '';
    let stopped = false;
    const instance = {
        stop: () => {
            stopped = true;
            worker.kill();
            if (activeNoIdleInstance === instance) activeNoIdleInstance = null;
        }
    };
    activeNoIdleInstance = instance;
    worker.stderr.on('data', data => {
        errorMessage = (errorMessage + data.toString()).slice(-4096);
    });
    const reportError = message => {
        console.error('No Idle:', message);
        NotificationManager.showNotification('No Idle', 'Could not start mouse movement. ' + message);
    };
    worker.on('error', error => {
        if (activeNoIdleInstance === instance) activeNoIdleInstance = null;
        reportError(error.message);
    });
    worker.on('close', code => {
        if (activeNoIdleInstance === instance) activeNoIdleInstance = null;
        if (!stopped && code !== 0 && code !== null) {
            reportError(errorMessage.trim() || 'Windows helper exited unexpectedly.');
        }
    });
}
/**
 * Stops the active No Idle instance
 */
function stopNoIdle() {
    if (activeNoIdleInstance) {
        activeNoIdleInstance.stop();
    }
}

// Handler to send available screens
ipcMain.on('get-available-screens', (event) => {
    const displays = screen.getAllDisplays();
    const primaryDisplay = screen.getPrimaryDisplay();

    const screenList = displays.map(display => ({
        id: display.id,
        isPrimary: display.id === primaryDisplay.id,
        bounds: display.bounds
    }));

    // Sort so primary is first
    screenList.sort((a, b) => b.isPrimary - a.isPrimary);

    event.reply('available-screens', screenList);
});

// Set up IPC handler for starting No Idle
ipcMain.on('start-no-idle', (event, config) => {
    startNoIdle(config);
});

module.exports = { noIdle, stopNoIdle };
