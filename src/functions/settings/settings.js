const path = require('path');
const fs = require('fs').promises;
const NotificationManager = require('../../internal/NotificationManager');

const { app, BrowserWindow, ipcMain, dialog } = require('electron');

let settingsWindow = null;
let lastFileDirectory;

/**
 * Handles file selection dialog
 * @returns {Promise<string>} Selected file path or empty string if cancelled
 */
ipcMain.handle('select-file', async () => {
    // Electron 43+ defaults to Downloads instead of remembering the last folder.
    const directoryStatePath = path.join(app.getPath('userData'), 'file-dialog-directory.json');
    if (!lastFileDirectory) {
        try {
            const savedDirectory = JSON.parse(await fs.readFile(directoryStatePath, 'utf8'));
            if (typeof savedDirectory === 'string') lastFileDirectory = savedDirectory;
        } catch (error) {
            if (error.code !== 'ENOENT') console.warn('Could not restore the file dialog folder:', error.message);
        }
    }
    const result = await dialog.showOpenDialog({
        defaultPath: lastFileDirectory || app.getPath('documents'),
        properties: ['openFile'],
        filters: [{ name: 'Ejecutables', extensions: ['exe'] }]
    });

    if (result.canceled || result.filePaths.length === 0) return '';
    lastFileDirectory = path.dirname(result.filePaths[0]);
    try {
        await fs.writeFile(directoryStatePath, JSON.stringify(lastFileDirectory), 'utf8');
    } catch (error) {
        console.warn('Could not remember the file dialog folder:', error.message);
    }
    return result.filePaths[0];
});

/**
 * Handles settings window close request
 */
ipcMain.on('close-settings-window', () => {
    if (settingsWindow) {
        settingsWindow.close();
    }
});

/**
 * Handles settings load request
 * @returns {Promise<Object>} Current settings
 */
ipcMain.handle('get-settings', async () => {
    try {
        const envPath = path.join(__dirname, '../../../settings.env');
        const data = await fs.readFile(envPath, 'utf8');
        
        return data.split('\n').reduce((settings, line) => {
            if (!line.trim()) return settings;

            let key, value;

            if (line.includes(': ')) {
                [key, value] = line.split(': ');
            } else if (line.includes('=')) {
                [key, ...valueParts] = line.split('=');
                value = valueParts.join('=');
            } else {
                return settings;
            }

            if (key && value) {
                key = key.trim();
                value = value.trim().replace(/^"(.*)"$/, '$1');
                settings[key] = value;
            }

            return settings;
        }, {});
    } catch (error) {
        console.error('Error al cargar los ajustes:', error);
        NotificationManager.showNotification('Error al cargar configuración', 'No se han podido cargar los ajustes.');
        return {};
    }
});

/**
 * Handles settings save request
 * @param {Event} event - IPC event
 * @param {Object} settings - Settings to save
 * @returns {Promise<boolean>} Success status
 */
ipcMain.handle('save-settings', async (event, settings) => {
    try {
        const envPath = path.join(__dirname, '../../../settings.env');
        const envContent = Object.entries(settings)
            .map(([key, value]) => `${key}="${value}"`)
            .join('\n');

        await fs.writeFile(envPath, envContent);
        
        NotificationManager.showNotification('Configuración guardada', 'Los ajustes se han guardado correctamente.');
        return true;
    } catch (error) {
        NotificationManager.showNotification('Error al guardar', 'No se han podido guardar los ajustes.');
        return false;
    }
});

/**
 * Handles settings reset request
 */
ipcMain.handle('reset-settings', async () => {
    try {
        const defaultSettings = {
            KASA_AIRE_MAC: "",
            LOL_PATH: "",
            POROFESSOR_PATH: "",
            MENU_SHUTDOWN_TIMER: "true",
            MENU_APPLICATIONS: "true",
            MENU_SYSTEM: "true",
            MENU_NO_IDLE: "true",
            MENU_LOL_POROFESSOR: "true",
            MENU_AIRE_ACONDICIONADO: "true"
        };

        const envPath = path.join(__dirname, '../../../settings.env');
        const envContent = Object.entries(defaultSettings)
            .map(([key, value]) => `${key}="${value}"`)
            .join('\n');

        await fs.writeFile(envPath, envContent);
        
        NotificationManager.showNotification('Configuración restaurada', 'Los ajustes se han restaurado correctamente.');
        return true;
    } catch (error) {
        NotificationManager.showNotification('Error al restaurar', 'No se han podido restaurar los ajustes.');
        return false;
    }
});

/**
 * Launches a BrowserWindow to manage application settings.
 * Uses an HTML file for user interface.
 */
function launchSettings() {
    if (settingsWindow) {
        settingsWindow.focus();
        return;
    }

    settingsWindow = new BrowserWindow({
        width: 700,
        height: 775,
        resizable: false,
        icon: path.join(__dirname, '../../img/icons/icon.png'),
        webPreferences: {
            nodeIntegration: true,
            contextIsolation: false
        }
    });

    settingsWindow.loadFile(path.join(__dirname, './index.html'));
    settingsWindow.setMenu(null);

    // Handle window close event to check for unsaved changes
    settingsWindow.on('close', (event) => {
        // The renderer will handle the close confirmation
        // This just cleans up the reference
    });

    settingsWindow.on('closed', () => {
        settingsWindow = null;
    });
}

module.exports = { launchSettings };
