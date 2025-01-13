const path = require('path');
const NotificationManager = require('../../../internal/NotificationManager.js');

const { BrowserWindow, ipcMain } = require('electron');

/**
 * Handles an IPC (Inter-Process Communication) request to randomize and return an option from the provided array.
 * If options array is empty, shows a notification indicating no options are available.
 * @param {string[]} options - Array of options from which to choose randomly.
 * @returns {string} - Randomly chosen option from the options array, or an empty string if options array is empty.
 */
ipcMain.handle('set-randomize', (event, options) => {
    if (options.length > 0) {
        const result = Math.floor(Math.random() * options.length);
        return options[result];
    } else {
        NotificationManager.showNotification('No se ha podido "randomizar"', 'No se ha podido escoger una opcion aletaroria, porque no hay opciones que escoger.');
        return '';
    }
});

/**
 * Launches a BrowserWindow to interactively select and display random options.
 * Uses an HTML file for user interface.
 */
function launchRandomizer() {
    let randomizerWindow = new BrowserWindow({
        width: 450,
        height: 500,
        resizable: false,
        icon: path.join(__dirname, '../../../img/icons/icon.png'),
        webPreferences: {
            nodeIntegration: true,
            contextIsolation: false
        }
    });

    randomizerWindow.loadFile(path.join(__dirname, './index.html'));

    randomizerWindow.setMenu(null);

    randomizerWindow.on('closed', () => {
        randomizerWindow = null;
    });
}

module.exports = { launchRandomizer };
