const path = require('path');

const { BrowserWindow } = require('electron');

/**
 * Launches a BrowserWindow to interactively convert images.
 * Uses an HTML file for user interface.
 */
function launchImageConverter() {
    let converterWindow = new BrowserWindow({
        width: 450,
        height: 400,
        resizable: false,
        icon: path.join(__dirname, '../../../img/icons/icon.png'),
        webPreferences: {
            nodeIntegration: true,
            contextIsolation: false
        }
    });

    converterWindow.loadFile(path.join(__dirname, './index.html'));
    
    converterWindow.setMenu(null);

    converterWindow.on('closed', () => {
        converterWindow = null;
    });
}

module.exports = { launchImageConverter };
