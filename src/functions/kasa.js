const arp = require('node-arp');
const NotificationManager = require('../internal/NotificationManager.js');

const { Client } = require("tplink-smarthome-api");

const client = new Client();
let cachedDeviceIp = null;

/**
 * Gets the IP address of a device on the local network from its MAC address.
 * @param {string} macAddress - The MAC address of the device.
 * @param {string} subnet - The subnet in which to search for the device.
 * @returns {Promise<string>} - A promise that resolves with the IP address of the device.
 * @throws {Error} - If the MAC address is not found in the ARP table.
 * @note This function only works if it is executed from a device on the same network as the Kasa device.
 */
async function getIpFromMac(macAddress, subnet) {
    return new Promise((resolve, reject) => {
        // Check if cached IP exists and is still valid
        if (cachedDeviceIp && isIpInSubnet(cachedDeviceIp, subnet)) {
            resolve(cachedDeviceIp); // Resolve with cached IP if still valid
        } else {
            performSearch();
        }

        function performSearch() {
            const hosts = Array.from({ length: 254 }, (_, i) => `${subnet}.${i + 1}`);
            let found = false;
            let pending = hosts.length;

            hosts.forEach(host => {
                arp.getMAC(host, (err, mac) => {
                    if (!err && mac && mac.toLowerCase() === macAddress.toLowerCase()) {
                        found = true;
                        cachedDeviceIp = host; // Cache the IP once found
                        resolve(host);
                    }
                    if (--pending === 0 && !found) {
                        reject(new Error('MAC address not found in ARP table'));
                    }
                });
            });
        }
    });
}

/**
 * Checks if an IP address belongs to a specific subnet.
 * @param {string} ip - The IP address to check.
 * @param {string} subnet - The subnet to compare against (e.g., '192.168.1').
 * @returns {boolean} - True if the IP belongs to the subnet, false otherwise.
 */
function isIpInSubnet(ip, subnet) {
    return ip.startsWith(subnet);
}

/**
 * Turns a Kasa smart plug on or off using its MAC address.
 * @param {string} macAddress - The MAC address of the device.
 * @param {string} subnet - The subnet in which to search for the device.
 * @returns {Promise<void>}
 * @note This function only works if it is executed from a device on the same network as the Kasa device.
 */
async function turnOnOff(macAddress, subnet) {
    try {
        const deviceIp = await getIpFromMac(macAddress, subnet);
        const device = await client.getDevice({ host: deviceIp });
        const powerState = await device.getPowerState();
        await device.setPowerState(!powerState);
        NotificationManager.showNotification(`Dispositivo ${!powerState ? 'encendido' : 'apagado'}`, `El dispositivo ${deviceIp} se ha ${!powerState ? 'encendido' : 'apagado'} correctamente.`);
    } catch (error) {
        console.error(`Error turning on/off device with MAC ${macAddress}: ${error.message}`);
        NotificationManager.showNotification(`Error al encender/apagar el dispositivo con MAC ${macAddress}`, error.message);
    }
}

module.exports = { turnOnOff };
