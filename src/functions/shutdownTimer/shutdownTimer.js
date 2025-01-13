const path = require('path');
const NotificationManager = require('../../internal/NotificationManager.js');

const { exec } = require('child_process');
const { BrowserWindow } = require('electron');

let shutdownScheduled = false;

/**
 * Sets a timer to shut down the computer after a specified number of minutes.
 * If `minutes` is 0, cancels any scheduled shutdown.
 * @param {number} minutes - Number of minutes after which the computer should shut down.
 */
function shutdownTimer(minutes) {
    if (minutes === 0) {
        if (!shutdownScheduled) {
            NotificationManager.showNotification('Cancelación inválida.', 'No hay ningún apagado programado para cancelar.');
            return;
        }

        exec('shutdown -a', (error) => {
            if (error) {
                console.error(`Error canceling shutdown: ${error.message}`);
                return;
            }
            console.log('Shutdown canceled.');
            shutdownScheduled = false;
        });
        return;
    }

    if (shutdownScheduled) {
        NotificationManager.showNotification('Apagado ya programado.', 'Ya hay un apagado programado.');
        return;
    }

    const command = `shutdown -s -t ${minutes * 60}`;

    exec(command, (error) => {
        if (error) {
            console.error(`Error: ${error.message}`);
            return;
        }

        console.log(`Command ${command} executed successfully.`);
        shutdownScheduled = true;
    });
};

/**
 * Opens a custom Electron window to set a shutdown timer interactively.
 * Uses an HTML file for user input.
 */
function customShutdownTimer() {
    let customTimerWindow = new BrowserWindow({
        width: 415,
        height: 405,
        resizable: false,
        icon: path.join(__dirname, '../../img/icons/icon.png'),
        webPreferences: {
            nodeIntegration: true,
            contextIsolation: false
        }
    });

    customTimerWindow.loadFile(path.join(__dirname, './index.html'));

    customTimerWindow.setMenu(null);

    customTimerWindow.on('closed', () => {
        customTimerWindow = null;
    });
};

module.exports = { shutdownTimer, customShutdownTimer };
