const { ipcRenderer } = require('electron');

document.addEventListener('DOMContentLoaded', loadSettings);

/**
 * Loads the settings from the main process and populates the form
 */
async function loadSettings() {
    try {
        const settings = await ipcRenderer.invoke('get-settings');

        document.getElementById('kasaSubnet').value = settings.KASA_SUBNET || '';
        document.getElementById('kasaAireMac').value = settings.KASA_AIRE_MAC || '';
        document.getElementById('lolPath').value = settings.LOL_PATH || '';
        document.getElementById('porofessorPath').value = settings.POROFESSOR_PATH || '';
    } catch (error) {
        console.error('Error al cargar los ajustes:', error);
    }
}

/**
 * Saves the settings from the form to the main process
 */
async function saveSettings() {
    const settings = {
        KASA_SUBNET: document.getElementById('kasaSubnet').value,
        KASA_AIRE_MAC: document.getElementById('kasaAireMac').value,
        LOL_PATH: document.getElementById('lolPath').value,
        POROFESSOR_PATH: document.getElementById('porofessorPath').value
    };

    try {
        await ipcRenderer.invoke('save-settings', settings);
    } catch (error) {
        console.error('Error al guardar los ajustes:', error);
    }
}

/**
 * Resets the settings to their default values
 */
async function resetSettings() {
    try {
        await ipcRenderer.invoke('reset-settings');
        await loadSettings();
    } catch (error) {
        console.error('Error al restaurar los ajustes:', error);
    }
}

/**
 * Selects a file using the main process dialog
 * @param {*} inputId - The ID of the input element to set the file path
 */
async function selectFile(inputId) {
    try {
        const filePath = await ipcRenderer.invoke('select-file');
        if (filePath) {
            document.getElementById(inputId).value = filePath;
        }
    } catch (error) {
        console.error('Error al seleccionar el archivo:', error);
    }
}
