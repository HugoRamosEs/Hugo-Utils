const path = require('path');
const dotenv = require('dotenv');
const NotificationManager = require('./internal/NotificationManager');
const TrayManager = require('./internal/TrayManager');
const TrayWindowManager = require('./internal/TrayWindowManager');

const { app, ipcMain, Menu } = require('electron');
const { readFileSync, existsSync, copyFileSync } = require('fs');
const { shutdownTimer, customShutdownTimer } = require('./functions/shutdownTimer/shutdownTimer');
const { runCleanupTasks, restartExplorer, defragmentDisks } = require('./functions/maintenance/maintenance');
const { launchRandomizer } = require('./functions/apps/randomizer/randomizer');
const { launchImageConverter } = require('./functions/apps/imgConverter/imgConverter');
const { noIdle, stopNoIdle } = require('./functions/noIdle/noIdle');
const { turnOnOff } = require('./functions/kasa');
const { launchLeagueAndPorofessor } = require('./functions/leagueOfLegends');
const { launchSettings } = require('./functions/settings/settings');

// Initialize global variables
let trayManager = null;
let trayWindowManager = null;
const packageJson = JSON.parse(readFileSync(path.join(__dirname, '../package.json'), 'utf-8'));

/**
 * Ensures settings.env exists, creating it from example if needed
 */
const ensureSettingsFile = () => {
    const settingsPath = path.join(__dirname, '../settings.env');
    const examplePath = path.join(__dirname, '../settings.env.example');
    
    if (!existsSync(settingsPath)) {
        if (existsSync(examplePath)) {
            copyFileSync(examplePath, settingsPath);
            console.log('settings.env created from settings.env.example');
        } else {
            // Fallback: create with default values if example doesn't exist
            const defaultSettings = `KASA_AIRE_MAC=""
LOL_PATH=""
POROFESSOR_PATH=""
MENU_SHUTDOWN_TIMER="true"
MENU_APPLICATIONS="true"
MENU_SYSTEM="true"
MENU_NO_IDLE="true"
MENU_LOL_POROFESSOR="true"
MENU_AIRE_ACONDICIONADO="true"`;
            require('fs').writeFileSync(settingsPath, defaultSettings, 'utf8');
            console.log('settings.env created with default values');
        }
    }
};

// Ensure settings.env exists before loading
ensureSettingsFile();

// Load environment variables from settings.env file
dotenv.config({ path: path.join(__dirname, '../settings.env'), quiet: true });

/**
 * Creates the menu template for the tray context menu
 * @returns {Array} Array of menu items
 */
const createMenuTemplate = () => {
    const menu = [
        {
            label: `Hugo-Utils - V.${packageJson.version}`,
            enabled: false,
        },
        { type: 'separator' }
    ];

    // Add menu items based on settings
    if (process.env.MENU_SHUTDOWN_TIMER !== 'false') {
        menu.push({
            label: 'Apagar PC en...',
            submenu: [
                { label: '15 min', click: () => shutdownTimer(15) },
                { label: '30 min', click: () => shutdownTimer(30) },
                { label: '1h', click: () => shutdownTimer(60) },
                { label: '2h', click: () => shutdownTimer(120) },
                { label: 'Tiempo personalizado...', click: () => customShutdownTimer() },
                { type: 'separator' },
                { label: 'Cancelar apagado', click: () => shutdownTimer(0) },
            ],
        });
    }

    if (process.env.MENU_APPLICATIONS !== 'false') {
        menu.push({
            label: 'Aplicaciones',
            submenu: [
                { label: 'Selector Aleatorio', click: () => launchRandomizer() },
                { label: 'Conversor de Imagenes', click: () => launchImageConverter() },
            ],
        });
    }

    if (process.env.MENU_SYSTEM !== 'false') {
        menu.push({
            label: 'Sistema',
            submenu: [
                { label: 'Reiniciar explorer.exe', click: () => restartExplorer() },
                { label: 'Limpiar disco y archivos temporales', click: () => runCleanupTasks() },
                { label: 'Desfragmentar/Optimizar discos duros', click: () => defragmentDisks() },
            ],
        });
    }

    if (process.env.MENU_NO_IDLE !== 'false') {
        menu.push({
            label: 'No Idle',
            click: () => noIdle(),
        });
    }

    if (process.env.MENU_LOL_POROFESSOR !== 'false') {
        menu.push({
            label: 'Lol + Porofessor',
            click: () => launchLeagueAndPorofessor(),
        });
    }

    if (process.env.MENU_AIRE_ACONDICIONADO !== 'false') {
        menu.push({
            label: 'Apagar/Encender Aire', 
            click: () => turnOnOff(process.env.KASA_AIRE_MAC),
        });
    }

    // Always show settings and exit
    menu.push(
        { type: 'separator' },
        {
            label: 'Ajustes',
            click: () => launchSettings(trayWindowManager),
        },
        {
            label: 'Salir',
            click: () => app.quit(),
        }
    );

    return menu;
};

/**
 * Updates environment variables with new settings
 * @param {Object} settings - New settings to apply
 */
const updateEnvironmentVariables = (settings) => {
    Object.entries(settings).forEach(([key, value]) => {
        process.env[key] = value;
    });
};

/**
 * Reloads the tray menu with current settings
 * @param {Object} newSettings - Optional new settings to apply
 */
const reloadTrayMenu = (newSettings = null) => {
    // Update environment variables if new settings provided
    if (newSettings) {
        updateEnvironmentVariables(newSettings);
    } else {
        // Reload environment variables from file
        delete require.cache[require.resolve('dotenv')];
        dotenv.config({ path: path.join(__dirname, '../settings.env'), quiet: true });
    }
    
    // Recreate and set the context menu
    if (trayManager && trayManager.tray) {
        const newMenu = Menu.buildFromTemplate(createMenuTemplate());
        trayManager.tray.setContextMenu(newMenu);
        trayManager.contextMenu = newMenu;
    }
};

/**
 * Initialize application settings and managers
 */
const initializeApp = () => {
    // Check if running on Windows
    if (process.platform !== 'win32') {
        NotificationManager.showNotification('Sistema operativo no soportado', 'Esta aplicacion solo está disponible en Windows.');
        app.quit();
        return;
    }

    // Set up Windows notification settings
    const appName = 'Hugo-Utils';
    app.setAppUserModelId(appName);

    // Initialize managers
    trayWindowManager = new TrayWindowManager();
    trayManager = new TrayManager({
        iconPath: path.join(__dirname, 'img/icons/icon.ico'),
        menuTemplate: createMenuTemplate(),
        tooltipText: `Hugo-Utils - V.${packageJson.version}`,
        trayWindowManager
    });

    trayManager.initialize();
};

/**
 * Set up application event listeners
 */
const setupEventListeners = () => {
    // Handle shutdown timer requests
    ipcMain.on('set-shutdown-timer', (event, totalTime) => {
        shutdownTimer(totalTime);
    });

    // Handle menu reload requests with settings
    ipcMain.on('reload-menu', (event, settings) => {
        reloadTrayMenu(settings);
    });

    // Prevent the application from closing when all windows are closed
    app.on('window-all-closed', (event) => {
        event.preventDefault();
    });

    // Clean up resources before quitting
    app.on('before-quit', () => {
        stopNoIdle();
        if (trayWindowManager) {
            trayWindowManager.destroy();
        }
        if (trayManager) {
            trayManager.destroy();
        }
    });
};

// Initialize the application when Electron is ready
app.whenReady().then(() => {
    initializeApp();
    setupEventListeners();
}).catch(error => {
    console.error('Error initializing application:', error);
    app.quit();
});
