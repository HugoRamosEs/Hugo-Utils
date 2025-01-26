const path = require('path');
const dotenv = require('dotenv');
const NotificationManager = require('./internal/NotificationManager');
const TrayManager = require('./internal/TrayManager');
const TrayWindowManager = require('./internal/TrayWindowManager');

const { app, ipcMain } = require('electron');
const { readFileSync } = require('fs');
const { shutdownTimer, customShutdownTimer } = require('./functions/shutdownTimer/shutdownTimer');
const { runCleanupTasks, restartExplorer, defragmentDisks } = require('./functions/maintenance/maintenance');
const { launchRandomizer } = require('./functions/apps/randomizer/randomizer');
const { launchImageConverter } = require('./functions/apps/imgConverter/imgConverter');
const { noIdle } = require('./functions/noIdle');
const { turnOnOff } = require('./functions/kasa');
const { launchLeagueAndPorofessor } = require('./functions/leagueOfLegends');
const { launchSettings } = require('./functions/settings/settings');

// Initialize global variables
let trayManager = null;
let trayWindowManager = null;
const packageJson = JSON.parse(readFileSync(path.join(__dirname, '../package.json'), 'utf-8'));

// Load environment variables from settings.env file
dotenv.config({ path: path.join(__dirname, '../settings.env') });

/**
 * Creates the menu template for the tray context menu
 * @returns {Array} Array of menu items
 */
const createMenuTemplate = () => [
    {
        label: `Hugo-Utils - V.${packageJson.version}`,
        enabled: false,
    },
    { type: 'separator' },
    {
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
    },
    {
        label: 'Aplicaciones',
        submenu: [
            { label: 'Selector Aleatorio', click: () => launchRandomizer() },
            { label: 'Convertidor de Imagenes', click: () => launchImageConverter() },
        ],
    },
    {
        label: 'Sistema',
        submenu: [
            { label: 'Reiniciar explorer.exe', click: () => restartExplorer() },
            { label: 'Limpiar disco y archivos temporales', click: () => runCleanupTasks() },
            { label: 'Desfragmentar/Optimizar discos duros', click: () => defragmentDisks() },
        ],
    },
    {
        label: 'No Idle',
        submenu: [
            { label: 'Activar en pantalla principal', click: () => noIdle(0) },
            { label: 'Activar en pantalla secundaria', click: () => noIdle(1) },
        ],
    },
    {
        label: 'Lol + Porofessor',
        click: () => launchLeagueAndPorofessor(),
    },
    {
        label: 'Apagar/Encender Aire', 
        click: () => turnOnOff(process.env.KASA_AIRE_MAC, process.env.KASA_SUBNET),
    },
    { type: 'separator' },
    {
        label: 'Ajustes',
        click: () => launchSettings(trayWindowManager),
    },
    {
        label: 'Salir',
        click: () => app.quit(),
    }
];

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

    // Prevent the application from closing when all windows are closed
    app.on('window-all-closed', (event) => {
        event.preventDefault();
    });

    // Clean up resources before quitting
    app.on('before-quit', () => {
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
