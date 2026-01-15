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

    // Calculate safe position avoiding Windows taskbar and notification area
    const HORIZONTAL_OFFSET_PERCENTAGE = 0.10;
    const VERTICAL_OFFSET_PERCENTAGE = 0.25;
    
    const horizontalOffset = Math.floor(selectedDisplay.bounds.width * HORIZONTAL_OFFSET_PERCENTAGE);
    const verticalOffset = Math.floor(selectedDisplay.bounds.height * VERTICAL_OFFSET_PERCENTAGE);

    const initialPosition = {
        x: selectedDisplay.bounds.x + selectedDisplay.bounds.width - horizontalOffset,
        y: selectedDisplay.bounds.y + selectedDisplay.bounds.height - verticalOffset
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
    let intervalTimeoutIds = [];

    // Handle different modes
    if (config.mode === 'timed') {
        // Stop after specified duration
        durationTimeoutId = setTimeout(() => {
            stopNoIdle();
            //NotificationManager.showNotification('No Idle stopped', `Movement stopped after ${config.duration} minute(s).`);
        }, config.duration * 60 * 1000);
    } else if (config.mode === 'interval') {
        // Interval mode: alternate between active and paused indefinitely
        const scheduleNextPhase = () => {
            if (!running) return;

            // Active phase
            isPaused = false;
            const activeTimeout = setTimeout(() => {
                if (!running) return;
                
                // Pause phase
                isPaused = true;
                const pauseTimeout = setTimeout(() => {
                    if (!running) return;
                    
                    // Reset mouse position and schedule next cycle
                    robot.moveMouse(initialPosition.x, initialPosition.y);
                    scheduleNextPhase();
                }, config.pauseDuration * 60 * 1000);
                
                intervalTimeoutIds.push(pauseTimeout);
            }, config.activeDuration * 60 * 1000);
            
            intervalTimeoutIds.push(activeTimeout);
        };

        // Start first cycle
        scheduleNextPhase();
    }

    // Store active instance for cleanup
    activeNoIdleInstance = {
        running: () => running,
        stop: () => {
            running = false;
            clearInterval(movementIntervalId);
            clearInterval(checkIntervalId);
            if (durationTimeoutId) clearTimeout(durationTimeoutId);
            intervalTimeoutIds.forEach(id => clearTimeout(id));
            intervalTimeoutIds = [];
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
