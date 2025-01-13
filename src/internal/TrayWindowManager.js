const { BrowserWindow, screen } = require('electron');

/**
 * Class that manages the tray window
 */
class TrayWindowManager {
    constructor() {
        this.invisibleWindow = null;
        this.initializeWindow();
    }

    /**
     * Initializes the tray window
     */
    initializeWindow() {
        this.invisibleWindow = new BrowserWindow({
            width: 1,
            height: 1,
            show: false,
            focusable: false,
            skipTaskbar: true,
            alwaysOnTop: true,
            type: 'toolbar',
            webPreferences: {
                nodeIntegration: true,
                contextIsolation: false
            },
            frame: false,
            transparent: true,
            hasShadow: false,
            thickFrame: false,
            resizable: false,
            fullscreenable: false,
            maximizable: false,
            minimizable: false
        });

        this.setupWindowBehavior();
    }

    /**
     * Sets up the behavior of the tray window
     */
    setupWindowBehavior() {
        this.invisibleWindow.setAlwaysOnTop(true, 'screen-saver', 1);
        this.invisibleWindow.setVisibleOnAllWorkspaces(true, {
            visibleOnFullScreen: true
        });

        this.invisibleWindow.on('blur', () => {
            this.invisibleWindow.setAlwaysOnTop(true, 'screen-saver', 1);
        });
    }

    /**
     * Shows the context menu at the cursor position
     * @param {*} contextMenu - The context menu to show
     */
    showContextMenu(contextMenu) {
        const cursor = screen.getCursorScreenPoint();
        
        this.invisibleWindow.setPosition(cursor.x, cursor.y);
        this.invisibleWindow.show();
        this.invisibleWindow.focus();
        this.invisibleWindow.setSkipTaskbar(true);
        
        contextMenu.popup({
            window: this.invisibleWindow,
            x: 0,
            y: 0,
            callback: () => {
                this.invisibleWindow.hide();
            }
        });
    }

    /**
     * Destroys the tray window
     */
    destroy() {
        if (this.invisibleWindow && !this.invisibleWindow.isDestroyed()) {
            this.invisibleWindow.destroy();
        }
    }
}

module.exports = TrayWindowManager;
