const { ipcRenderer } = require('electron');

// Store original settings for change detection
let originalSettings = {};
let hasUnsavedChanges = false;

document.addEventListener('DOMContentLoaded', () => {
    loadSettings();
    setupChangeDetection();
    setupBeforeUnloadHandler();
});

/**
 * Sets up change detection for all form elements
 */
function setupChangeDetection() {
    const inputs = document.querySelectorAll('input');
    inputs.forEach(input => {
        input.addEventListener('input', checkForChanges);
        input.addEventListener('change', checkForChanges);
    });
}

/**
 * Sets up beforeunload handler to prevent accidental window closing
 */
function setupBeforeUnloadHandler() {
    window.addEventListener('beforeunload', (event) => {
        if (hasUnsavedChanges) {
            event.preventDefault();
            event.returnValue = '';
        }
    });
}

/**
 * Checks if current form values differ from original settings
 */
function checkForChanges() {
    const currentSettings = getCurrentFormSettings();
    hasUnsavedChanges = JSON.stringify(currentSettings) !== JSON.stringify(originalSettings);
    
    // Update save button visual state
    const saveButton = document.getElementById('save');
    if (hasUnsavedChanges) {
        saveButton.style.opacity = '1';
        saveButton.style.fontWeight = '600';
    } else {
        saveButton.style.opacity = '0.8';
        saveButton.style.fontWeight = '500';
    }
}

/**
 * Gets current form settings
 * @returns {Object} Current form settings
 */
function getCurrentFormSettings() {
    return {
        KASA_AIRE_MAC: document.getElementById('kasaAireMac').value,
        LOL_PATH: document.getElementById('lolPath').value,
        POROFESSOR_PATH: document.getElementById('porofessorPath').value,
        MENU_SHUTDOWN_TIMER: document.getElementById('menuShutdownTimer').checked.toString(),
        MENU_APPLICATIONS: document.getElementById('menuApplications').checked.toString(),
        MENU_SYSTEM: document.getElementById('menuSystem').checked.toString(),
        MENU_NO_IDLE: document.getElementById('menuNoIdle').checked.toString(),
        MENU_LOL_POROFESSOR: document.getElementById('menuLolPorofessor').checked.toString(),
        MENU_AIRE_ACONDICIONADO: document.getElementById('menuAireAcondicionado').checked.toString()
    };
}

/**
 * Loads the settings from the main process and populates the form
 */
async function loadSettings() {
    try {
        const settings = await ipcRenderer.invoke('get-settings');
        
        // Store original settings for change detection
        originalSettings = {
            KASA_AIRE_MAC: settings.KASA_AIRE_MAC || '',
            LOL_PATH: settings.LOL_PATH || '',
            POROFESSOR_PATH: settings.POROFESSOR_PATH || '',
            MENU_SHUTDOWN_TIMER: (settings.MENU_SHUTDOWN_TIMER !== 'false').toString(),
            MENU_APPLICATIONS: (settings.MENU_APPLICATIONS !== 'false').toString(),
            MENU_SYSTEM: (settings.MENU_SYSTEM !== 'false').toString(),
            MENU_NO_IDLE: (settings.MENU_NO_IDLE !== 'false').toString(),
            MENU_LOL_POROFESSOR: (settings.MENU_LOL_POROFESSOR !== 'false').toString(),
            MENU_AIRE_ACONDICIONADO: (settings.MENU_AIRE_ACONDICIONADO !== 'false').toString()
        };

        // Load general settings
        document.getElementById('kasaAireMac').value = originalSettings.KASA_AIRE_MAC;
        document.getElementById('lolPath').value = originalSettings.LOL_PATH;
        document.getElementById('porofessorPath').value = originalSettings.POROFESSOR_PATH;

        // Load menu visibility settings
        document.getElementById('menuShutdownTimer').checked = originalSettings.MENU_SHUTDOWN_TIMER === 'true';
        document.getElementById('menuApplications').checked = originalSettings.MENU_APPLICATIONS === 'true';
        document.getElementById('menuSystem').checked = originalSettings.MENU_SYSTEM === 'true';
        document.getElementById('menuNoIdle').checked = originalSettings.MENU_NO_IDLE === 'true';
        document.getElementById('menuLolPorofessor').checked = originalSettings.MENU_LOL_POROFESSOR === 'true';
        document.getElementById('menuAireAcondicionado').checked = originalSettings.MENU_AIRE_ACONDICIONADO === 'true';
        
        // Reset change detection
        hasUnsavedChanges = false;
    } catch (error) {
        console.error('Error loading settings:', error);
    }
}

/**
 * Saves the settings from the form to the main process and closes the window
 */
async function saveSettings() {
    const settings = getCurrentFormSettings();

    try {
        const success = await ipcRenderer.invoke('save-settings', settings);
        if (success) {
            // Update original settings and reset change detection
            originalSettings = { ...settings };
            hasUnsavedChanges = false;
            
            // Send settings along with reload request for immediate update
            ipcRenderer.send('reload-menu', settings);
            
            // Close window after successful save
            ipcRenderer.send('close-settings-window');
        }
    } catch (error) {
        console.error('Error saving settings:', error);
    }
}

/**
 * Resets the settings to their default values
 */
async function resetSettings() {
    try {
        const success = await ipcRenderer.invoke('reset-settings');
        if (success) {
            await loadSettings();
            
            // Get the default settings and reload menu immediately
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
            ipcRenderer.send('reload-menu', defaultSettings);
        }
    } catch (error) {
        console.error('Error resetting settings:', error);
    }
}

/**
 * Handles window close request
 */
function closeWindow() {
    if (hasUnsavedChanges) {
        showConfirmDialog();
    } else {
        ipcRenderer.send('close-settings-window');
    }
}

/**
 * Shows the confirmation dialog
 */
function showConfirmDialog() {
    document.getElementById('confirmDialog').style.display = 'flex';
}

/**
 * Hides the confirmation dialog
 */
function hideConfirmDialog() {
    document.getElementById('confirmDialog').style.display = 'none';
}

/**
 * Saves settings and closes the window
 */
async function saveAndClose() {
    await saveSettings();
    // The saveSettings function now handles closing the window
    hideConfirmDialog();
}

/**
 * Discards changes and closes the window
 */
function discardAndClose() {
    hasUnsavedChanges = false;
    ipcRenderer.send('close-settings-window');
    hideConfirmDialog();
}

/**
 * Cancels the close operation
 */
function cancelClose() {
    hideConfirmDialog();
}

/**
 * Selects a file using the main process dialog
 * @param {string} inputId - The ID of the input element to set the file path
 */
async function selectFile(inputId) {
    try {
        const filePath = await ipcRenderer.invoke('select-file');
        if (filePath) {
            document.getElementById(inputId).value = filePath;
            checkForChanges(); // Check for changes after file selection
        }
    } catch (error) {
        console.error('Error selecting file:', error);
    }
}