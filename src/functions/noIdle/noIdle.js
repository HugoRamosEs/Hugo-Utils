const path = require('path');
const robot = require('@jitsi/robotjs');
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

    const initialPosition = {
        x: selectedDisplay.bounds.x + selectedDisplay.bounds.width - 250,
        y: selectedDisplay.bounds.y + selectedDisplay.bounds.height - 250
    };

    let running = true;
    let direction = 1;
    const distance = 100;
    const speed = 30;
    let isPaused = false;

    robot.moveMouse(initialPosition.x, initialPosition.y);

    // Movement interval
    const movementIntervalId = setInterval(() => {
        if (!running || isPaused) {
            return;
        }

        let currentPosition = robot.getMousePos();

        // Stop if user moves mouse away from initial Y position
        if (currentPosition.y !== initialPosition.y) {
            stopNoIdle();
            return;
        }

        let newX = currentPosition.x + direction * 10;
        if (newX > initialPosition.x + distance || newX < initialPosition.x - distance) {
            direction *= -1;
        }
        robot.moveMouse(newX, currentPosition.y);
    }, speed);

    // Position check interval
    const checkIntervalId = setInterval(() => {
        if (!running) return;
        
        const currentPosition = robot.getMousePos();
        if (currentPosition.y !== initialPosition.y) {
            stopNoIdle();
        }
    }, 100);

    let durationTimeoutId = null;
    let intervalTimeoutId = null;

    // Handle different modes
    if (config.mode === 'timed') {
        // Stop after specified duration
        durationTimeoutId = setTimeout(() => {
            stopNoIdle();
            //NotificationManager.showNotification('No Idle stopped', `Movement stopped after ${config.duration} minute(s).`);
        }, config.duration * 60 * 1000);
    } else if (config.mode === 'interval') {
        // Interval mode: alternate between active and paused
        let isActive = true;
        
        const scheduleNextPhase = () => {
            if (!running) return;

            if (isActive) {
                // Switch to pause phase
                isPaused = true;
                isActive = false;
                intervalTimeoutId = setTimeout(() => {
                    isPaused = false;
                    isActive = true;
                    // Reset mouse position
                    robot.moveMouse(initialPosition.x, initialPosition.y);
                    scheduleNextPhase();
                }, config.pauseDuration * 60 * 1000);
            } else {
                // Switch to active phase
                isPaused = false;
                isActive = true;
                intervalTimeoutId = setTimeout(() => {
                    isPaused = true;
                    isActive = false;
                    scheduleNextPhase();
                }, config.activeDuration * 60 * 1000);
            }
        };

        // Start first active phase
        intervalTimeoutId = setTimeout(() => {
            isPaused = true;
            isActive = false;
            scheduleNextPhase();
        }, config.activeDuration * 60 * 1000);
    }

    // Store active instance for cleanup
    activeNoIdleInstance = {
        running: () => running,
        stop: () => {
            running = false;
            clearInterval(movementIntervalId);
            clearInterval(checkIntervalId);
            if (durationTimeoutId) clearTimeout(durationTimeoutId);
            if (intervalTimeoutId) clearTimeout(intervalTimeoutId);
            activeNoIdleInstance = null;
        }
    };

    // Show notification
    let modeText = 'continuous movement';
    if (config.mode === 'timed') {
        modeText = `${config.duration} minute(s)`;
    } else if (config.mode === 'interval') {
        modeText = `${config.activeDuration}min active / ${config.pauseDuration}min pause`;
    }
    
    //const screenText = config.screenIndex === 0 ? 'primary screen' : 'secondary screen';
    //NotificationManager.showNotification('No Idle activated', `Mouse movement started on ${screenText} (${modeText}).`);
}

/**
 * Stops the active No Idle instance
 */
function stopNoIdle() {
    if (activeNoIdleInstance) {
        activeNoIdleInstance.stop();
    }
}

// Set up IPC handler for starting No Idle
ipcMain.on('start-no-idle', (event, config) => {
    startNoIdle(config);
});

module.exports = { noIdle, stopNoIdle };
