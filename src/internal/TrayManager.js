const { Tray, Menu } = require('electron');

/**
 * Manages the tray icon and its context menu
 */
class TrayManager {
    constructor(options) {
        this.options = options;
        this.tray = null;
        this.contextMenu = null;
        this.trayWindowManager = options.trayWindowManager;
    }

    /**
     * Initializes the tray icon and its context menu
     */
    initialize() {
        this.tray = new Tray(this.options.iconPath);
        this.createContextMenu();
        this.setupEventListeners();
    }

    /**
     * Creates the context menu for the tray icon
     */
    createContextMenu() {
        this.contextMenu = Menu.buildFromTemplate(this.options.menuTemplate);
        this.tray.setToolTip(this.options.tooltipText);
        this.tray.setContextMenu(this.contextMenu);
    }

    /**
     * Sets up event listeners for the tray icon
     */
    setupEventListeners() {
        this.tray.on('right-click', () => {
            this.trayWindowManager.showContextMenu(this.contextMenu);
        });
    }

    /**
     * Destroys the tray icon and its context menu
     */
    destroy() {
        if (this.tray) {
            this.tray.destroy();
        }
    }
}

module.exports = TrayManager;
