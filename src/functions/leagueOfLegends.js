const NotificationManager = require('../internal/NotificationManager.js');

const { exec } = require('child_process');

/**
 * Launches League of Legends and Porofessor simultaneously
 * @returns {Promise} Promise that resolves when both apps are launched
 */
const launchLeagueAndPorofessor = async () => {
    try {
        const launches = [

            // Launch League of Legends
            new Promise((resolve, reject) => {
                const lolPath = process.env.LOL_PATH;
                if (!lolPath) {
                    reject(new Error('LOL_PATH no está configurado'));
                    return;
                }

                const exeIndex = lolPath.toLowerCase().indexOf('.exe');
                if (exeIndex === -1) {
                    reject(new Error('Formato de ruta inválido para LOL_PATH'));
                    return;
                }

                const execPath = lolPath.substring(0, exeIndex + 4);
                const args = lolPath.substring(exeIndex + 4).trim();

                exec(`"${execPath}" ${args}`, (error) => {
                    if (error) {
                        reject(error);
                    } else {
                        resolve();
                    }
                });
            }),

            // Launch Porofessor
            new Promise((resolve, reject) => {
                const profPath = process.env.POROFESSOR_PATH;
                if (!profPath) {
                    reject(new Error('POROFESSOR_PATH no está configurado'));
                    return;
                }

                const exeIndex = profPath.toLowerCase().indexOf('.exe');
                if (exeIndex === -1) {
                    reject(new Error('Formato de ruta inválido para POROFESSOR_PATH'));
                    return;
                }

                const execPath = profPath.substring(0, exeIndex + 4);
                const args = profPath.substring(exeIndex + 4).trim();

                exec(`"${execPath}" ${args}`, (error) => {
                    if (error) {
                        reject(error);
                    } else {
                        resolve();
                    }
                });
            })
        ];

        await Promise.all(launches);
        NotificationManager.showNotification('Aplicaciones iniciadas', 'League of Legends y Porofessor se han iniciado correctamente');
    } catch (error) {
        console.error('Error launching apps:', error);
        NotificationManager.showNotification('Error al iniciar aplicaciones', 'Ha ocurrido un error al iniciar las aplicaciones');
    }
};

module.exports = { launchLeagueAndPorofessor };
